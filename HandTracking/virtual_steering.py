import math
import time
import numpy as np
import cv2

class VirtualSteeringWheel:
    def __init__(self, calibration_manager):
        self.calib = calibration_manager
        self.current_steering = 0.0      # Smoothed output [-1.0 .. +1.0]
        self.raw_steering = 0.0          # Unfiltered output [-1.0 .. +1.0]
        self.current_wheel_angle_deg = 0.0 # Current angle relative to neutral
        self.raw_angle_deg = 0.0         # Absolute angle between palms
        self.filtered_angle_deg = 0.0    # Smoothed angle before steering mapping
        self.last_valid_detection_time = -999.0
        self.last_update_time = time.monotonic()
        self.palm_left = None            # (x, y) normalized [0..1]
        self.palm_right = None           # (x, y) normalized [0..1]
        self.hand_distance = 0.0
        self.active_hands = []           # Hands accepted by the player-lock gate

    def _select_player_hands(self, hands_landmarks, comfort_mode):
        """Reject hand detections that do not match the calibrated player area."""
        if not hands_landmarks:
            return []

        # During calibration we must accept the current pose so it can become the lock target.
        if self.calib.is_calibrating:
            if comfort_mode and len(hands_landmarks) >= 1:
                return [hands_landmarks[0]]
            return list(hands_landmarks[:2]) if len(hands_landmarks) >= 2 else []

        lock_enabled = self.calib.data.get("player_lock_enabled", True)
        lock_calibrated = self.calib.data.get("player_lock_calibrated", False)
        if not lock_enabled or not lock_calibrated:
            if comfort_mode and len(hands_landmarks) >= 1:
                return [hands_landmarks[0]] if len(hands_landmarks) == 1 else list(hands_landmarks[:2])
            return list(hands_landmarks[:2]) if len(hands_landmarks) >= 2 else []

        if comfort_mode and len(hands_landmarks) == 1:
            # Comfort mode intentionally accepts the hand anywhere in frame.
            # There is no face identity check in this pipeline, so a hand
            # crossing the face must not invalidate steering.
            return [hands_landmarks[0]]

        if len(hands_landmarks) < 2:
            return []

        palms = [self.calculate_palm_center(hand) for hand in hands_landmarks[:2]]
        center = (
            (palms[0][0] + palms[1][0]) * 0.5,
            (palms[0][1] + palms[1][1]) * 0.5
        )
        distance = math.hypot(palms[1][0] - palms[0][0], palms[1][1] - palms[0][1])
        target_center = (
            self.calib.data.get("neutral_center_x", 0.5),
            self.calib.data.get("neutral_center_y", 0.5)
        )
        center_error = math.hypot(center[0] - target_center[0], center[1] - target_center[1])
        center_radius = self.calib.data.get("player_lock_center_radius", 0.32)
        target_distance = max(0.01, self.calib.data.get("neutral_distance", 0.35))
        distance_ratio = distance / target_distance
        distance_tolerance = self.calib.data.get("player_lock_distance_tolerance", 0.65)

        if center_error > center_radius or distance_ratio < (1.0 - distance_tolerance) or distance_ratio > (1.0 + distance_tolerance):
            # In Comfort mode, keep driving if one of the hands still matches the
            # calibrated single-hand area. This prevents an extra person's hand
            # from forcing a complete tracking loss when the player's hand is valid.
            if comfort_mode:
                target = (
                    self.calib.data.get("comfort_neutral_x", self.calib.data.get("neutral_hand_x", 0.5)),
                    self.calib.data.get("comfort_neutral_y", self.calib.data.get("neutral_hand_y", 0.5))
                )
                nearest_index = min(
                    range(len(palms)),
                    key=lambda index: math.hypot(palms[index][0] - target[0], palms[index][1] - target[1])
                )
                nearest_error = math.hypot(
                    palms[nearest_index][0] - target[0],
                    palms[nearest_index][1] - target[1]
                )
                radius = self.calib.data.get("player_lock_hand_radius", 0.34)
                if nearest_error <= radius:
                    return [hands_landmarks[nearest_index]]
            return []
        return list(hands_landmarks[:2])

    def _relax_to_center(self):
        now = time.monotonic()
        dt = min(0.1, max(0.0, now - self.last_update_time))
        self.last_update_time = now

        # Ignore a short MediaPipe dropout. This prevents one missed frame from
        # snapping the car toward the center while the player is still driving.
        grace = max(0.0, float(self.calib.data.get("tracking_grace_sec", 0.18)))
        if now - self.last_valid_detection_time > grace:
            return_speed = max(0.1, float(self.calib.data.get("tracking_return_speed", 4.5)))
            alpha = 1.0 - math.exp(-return_speed * dt)
            self.current_steering += (0.0 - self.current_steering) * alpha
            if abs(self.current_steering) < 0.01:
                self.current_steering = 0.0

        self.raw_steering = 0.0
        self.current_wheel_angle_deg = self.filtered_angle_deg
        self.palm_left = None
        self.palm_right = None
        self.hand_distance = 0.0

    def is_tracking_valid(self, comfort_mode=False):
        """Keep the UDP input alive during a short, harmless detector dropout."""
        required_hands = 1 if comfort_mode else 2
        if len(self.active_hands) >= required_hands:
            return True
        grace = max(0.0, float(self.calib.data.get("tracking_grace_sec", 0.18)))
        return time.monotonic() - self.last_valid_detection_time <= grace

    @staticmethod
    def calculate_palm_center(landmarks):
        """
        Tính trọng tâm lòng bàn tay từ các điểm mốc:
        0 (cổ tay), 5 (gốc ngón trỏ), 9 (gốc ngón giữa), 13 (gốc ngón áp út), 17 (gốc ngón út).
        """
        indices = [0, 5, 9, 13, 17]
        cx = sum(landmarks[i].x for i in indices) / len(indices)
        cy = sum(landmarks[i].y for i in indices) / len(indices)
        return (cx, cy)

    def update(self, hands_landmarks, image_width, image_height, comfort_mode=False):
        """
        Cập nhật góc lái từ 2 bàn tay phát hiện được.
        hands_landmarks: danh sách landmarks của các bàn tay.
        """
        self.active_hands = self._select_player_hands(hands_landmarks, comfort_mode)

        if comfort_mode and len(self.active_hands) == 1:
            palm = self.calculate_palm_center(self.active_hands[0])
            self.palm_left = palm
            self.palm_right = None
            self.hand_distance = 0.0

            neutral_x = self.calib.data.get(
                "comfort_neutral_x",
                self.calib.data.get("neutral_hand_x", 0.5)
            )
            offset_x = palm[0] - neutral_x
            dead_zone = self.calib.data.get("comfort_dead_zone_x", 0.06)
            max_offset = max(0.05, self.calib.data.get("comfort_max_offset_x", 0.24))
            abs_offset = abs(offset_x)
            if abs_offset <= dead_zone:
                raw_val = 0.0
            else:
                effective = (abs_offset - dead_zone) / max(0.01, max_offset - dead_zone)
                effective = min(1.0, max(0.0, effective))
                effective = effective ** max(0.5, float(
                    self.calib.data.get("comfort_curve_exponent", 1.0)
                ))
                effective *= max(0.1, float(self.calib.data.get("comfort_steering_gain", 1.25)))
                raw_val = math.copysign(min(1.0, effective), offset_x)

            if self.calib.data.get("invert_steering", False):
                raw_val = -raw_val

            self.raw_steering = raw_val
            self.current_wheel_angle_deg = float(np.clip(
                (offset_x / max_offset) * self.calib.data.get("max_steering_angle_deg", 35.0),
                -180.0, 180.0
            ))
            alpha = min(1.0, max(0.05, float(self.calib.data.get("comfort_smoothing", 0.38))))
            self.current_steering = (alpha * self.raw_steering) + ((1.0 - alpha) * self.current_steering)
            self.current_steering = float(np.clip(self.current_steering, -1.0, 1.0))
            now = time.monotonic()
            self.last_valid_detection_time = now
            self.last_update_time = now

            if self.calib.is_calibrating:
                self.calib.add_sample(
                    0.0,
                    0.0,
                    hand_x=palm[0],
                    hand_y=palm[1]
                )
            return self.current_steering, self.current_wheel_angle_deg

        if len(self.active_hands) < 2:
            # Mất dấu hoặc bị player-lock từ chối -> từ từ trả lái về 0
            self._relax_to_center()
            return self.current_steering, 0.0

        hands_landmarks = self.active_hands

        # Tính tọa độ tâm 2 lòng bàn tay
        palms = [self.calculate_palm_center(lm) for lm in hands_landmarks[:2]]

        # Trong ảnh webcam đã được lật gương (mirrored):
        # Bàn tay có x nhỏ hơn nằm bên trái màn hình (tay trái của người lái)
        # Bàn tay có x lớn hơn nằm bên phải màn hình (tay phải của người lái)
        if palms[0][0] < palms[1][0]:
            p_left, p_right = palms[0], palms[1]
        else:
            p_left, p_right = palms[1], palms[0]

        self.palm_left = p_left
        self.palm_right = p_right

        # Vector từ tay trái sang tay phải (hệ tọa độ pixel thực tế)
        dx = (p_right[0] - p_left[0]) * image_width
        dy = (p_right[1] - p_left[1]) * image_height

        self.hand_distance = math.sqrt((p_right[0] - p_left[0])**2 + (p_right[1] - p_left[1])**2)

        # Tính góc nghiêng (độ):
        # Trong ảnh máy tính (trục y hướng xuống):
        # - Quay vô lăng sang TRÁI: tay trái hạ xuống (y_L tăng), tay phải nâng lên (y_R giảm) -> dy < 0 -> angle < 0
        # - Quay vô lăng sang PHẢI: tay trái nâng lên (y_L giảm), tay phải hạ xuống (y_R tăng) -> dy > 0 -> angle > 0
        self.raw_angle_deg = math.degrees(math.atan2(dy, dx))

        # Nếu đang trong quá trình hiệu chuẩn thì gửi mẫu vào CalibrationManager
        if self.calib.is_calibrating:
            self.calib.add_sample(
                self.raw_angle_deg,
                self.hand_distance,
                center_x=(p_left[0] + p_right[0]) * 0.5,
                center_y=(p_left[1] + p_right[1]) * 0.5
            )

        # Trừ đi góc trung hòa đã hiệu chuẩn
        neutral = self.calib.data.get("neutral_angle_deg", 0.0)
        delta_angle = self.raw_angle_deg - neutral

        # Chuẩn hóa về khoảng [-180, 180]
        while delta_angle > 180.0:
            delta_angle -= 360.0
        while delta_angle < -180.0:
            delta_angle += 360.0

        # Filter the physical wheel angle before mapping it to steering. This
        # removes small palm-jitter without adding a large input delay.
        now = time.monotonic()
        angle_alpha = min(1.0, max(0.05, float(
            self.calib.data.get("steering_angle_smoothing", 0.32)
        )))
        if now - self.last_valid_detection_time > max(0.35, float(
            self.calib.data.get("tracking_grace_sec", 0.18)
        )):
            self.filtered_angle_deg = delta_angle
        else:
            angle_error = (delta_angle - self.filtered_angle_deg + 180.0) % 360.0 - 180.0
            self.filtered_angle_deg += angle_error * angle_alpha
        self.filtered_angle_deg = (self.filtered_angle_deg + 180.0) % 360.0 - 180.0
        self.last_valid_detection_time = now
        self.last_update_time = now
        delta_angle = self.filtered_angle_deg
        self.current_wheel_angle_deg = delta_angle

        # Áp dụng Dead zone & Góc lái tối đa
        dead_zone = self.calib.data.get("dead_zone_deg", 5.0)
        max_angle = self.calib.data.get("max_steering_angle_deg", 35.0)

        abs_delta = abs(delta_angle)
        if abs_delta <= dead_zone:
            raw_val = 0.0
        else:
            effective = (abs_delta - dead_zone) / max(0.1, (max_angle - dead_zone))
            effective = min(1.0, max(0.0, effective))
            effective = effective ** max(0.5, float(self.calib.data.get("steering_curve_exponent", 1.35)))
            raw_val = math.copysign(effective, delta_angle)

        # Tùy chọn đảo chiều lái (Invert Steering)
        if self.calib.data.get("invert_steering", False):
            raw_val = -raw_val

        self.raw_steering = raw_val

        # Lọc mượt (Exponential Moving Average smoothing)
        alpha = self.calib.data.get("steering_smoothing", 0.35)
        self.current_steering = (alpha * self.raw_steering) + ((1.0 - alpha) * self.current_steering)
        self.current_steering = float(np.clip(self.current_steering, -1.0, 1.0))

        return self.current_steering, self.current_wheel_angle_deg

    def draw_visualization(self, image, comfort_mode=False):
        """
        Vẽ giao diện vô lăng ảo trực tiếp lên khung hình OpenCV.
        """
        h, w = image.shape[:2]
        if self.palm_left is None:
            prompt = "DUA 1 TAY LEN TRUOC CAMERA DE LAI" if comfort_mode else "DUA CA 2 TAY LEN TRUOC CAMERA DE LAI"
            cv2.putText(image, prompt,
                        (w // 2 - 240, h // 2), cv2.FONT_HERSHEY_SIMPLEX, 0.7, (0, 165, 255), 2)
            return

        if self.palm_right is None:
            pt = (int(self.palm_left[0] * w), int(self.palm_left[1] * h))
            steer_abs = abs(self.current_steering)
            color = (0, 255, 128) if steer_abs < 0.2 else ((0, 220, 255) if steer_abs < 0.65 else (0, 90, 255))
            cv2.circle(image, pt, 18, color, 3, cv2.LINE_AA)
            cv2.putText(image, "COMFORT 1 TAY", (pt[0] - 80, pt[1] - 28),
                        cv2.FONT_HERSHEY_SIMPLEX, 0.55, color, 2, cv2.LINE_AA)
            direction_text = "THANG"
            if self.current_steering < -0.05:
                direction_text = f"TRAI ({abs(self.current_steering) * 100:.0f}%)"
            elif self.current_steering > 0.05:
                direction_text = f"PHAI ({self.current_steering * 100:.0f}%)"
            cv2.putText(image, f"Huong: {direction_text}", (pt[0] - 80, pt[1] + 42),
                        cv2.FONT_HERSHEY_SIMPLEX, 0.5, (255, 255, 255), 2, cv2.LINE_AA)
            return

        pt_l = (int(self.palm_left[0] * w), int(self.palm_left[1] * h))
        pt_r = (int(self.palm_right[0] * w), int(self.palm_right[1] * h))
        center_x = (pt_l[0] + pt_r[0]) // 2
        center_y = (pt_l[1] + pt_r[1]) // 2
        wheel_radius = int(math.hypot(pt_r[0] - pt_l[0], pt_r[1] - pt_l[1]) / 2)

        # Màu sắc vô lăng thay đổi theo góc bẻ lái: Xanh lá (thẳng), Vàng (vừa), Đỏ (gắt)
        steer_abs = abs(self.current_steering)
        if steer_abs < 0.2:
            color = (0, 255, 128) # Xanh lá
        elif steer_abs < 0.65:
            color = (0, 220, 255) # Vàng cam
        else:
            color = (0, 90, 255)  # Cam đỏ

        # 1. Vẽ vòng tròn vô lăng ảo nối 2 tay
        if wheel_radius > 20:
            cv2.circle(image, (center_x, center_y), wheel_radius, color, 3, cv2.LINE_AA)
            cv2.circle(image, (center_x, center_y), 6, (255, 255, 255), -1, cv2.LINE_AA)

        # 2. Vẽ thanh nối 2 tâm bàn tay
        cv2.line(image, pt_l, pt_r, color, 4, cv2.LINE_AA)

        # 3. Vẽ biểu tượng tay trái và tay phải
        cv2.circle(image, pt_l, 14, (255, 120, 0), -1, cv2.LINE_AA) # Xanh dương
        cv2.circle(image, pt_r, 14, (0, 200, 255), -1, cv2.LINE_AA) # Vàng
        cv2.putText(image, "L", (pt_l[0] - 6, pt_l[1] + 5), cv2.FONT_HERSHEY_SIMPLEX, 0.5, (255, 255, 255), 2)
        cv2.putText(image, "R", (pt_r[0] - 6, pt_r[1] + 5), cv2.FONT_HERSHEY_SIMPLEX, 0.5, (0, 0, 0), 2)

        # 4. Hiển thị góc quay độ và giá trị lái
        direction_text = "THANG"
        if self.current_steering < -0.05:
            direction_text = f"TRAI ({abs(self.current_steering)*100:.0f}%)"
        elif self.current_steering > 0.05:
            direction_text = f"PHAI ({self.current_steering*100:.0f}%)"

        info_str = f"Goc: {self.current_wheel_angle_deg:+.1f} deg | Huong: {direction_text}"
        cv2.putText(image, info_str, (center_x - 130, center_y - wheel_radius - 15),
                    cv2.FONT_HERSHEY_SIMPLEX, 0.6, (255, 255, 255), 2, cv2.LINE_AA)
