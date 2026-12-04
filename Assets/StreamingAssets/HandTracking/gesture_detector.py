import time
import math

class HandPoseState:
    UNKNOWN = "UNKNOWN"
    OPEN_PALM = "OPEN_PALM"
    FIST = "FIST"
    GRIP = "GRIP"
    V_SIGN = "V_SIGN"
    INDEX_POINT = "INDEX_POINT"

class GestureDetector:
    def __init__(self, calibration_manager):
        self.calib = calibration_manager
        
        # Sequence IDs for discrete events (sent to Unity)
        self.nitro_press_id = 0
        self.item_press_id = 0

        # State machines & release-to-rearm protection
        self.nitro_armed = True
        self.item_armed = True
        
        # Timing trackers
        self.nitro_gesture_start_time = 0.0
        self.item_gesture_start_time = 0.0
        self.last_nitro_trigger_time = 0.0
        self.last_item_trigger_time = 0.0

        # Active status
        self.current_gesture_name = "STEERING (LÁI XE)"
        self.is_braking = False
        self.is_drifting = False
        self.is_auto_throttle = True

    @staticmethod
    def _distance(p1, p2):
        return math.hypot(p1.x - p2.x, p1.y - p2.y)

    def analyze_hand_shape(self, landmarks, palm_center):
        """
        Phân tích trạng thái bàn tay:
        - Mở hoàn toàn (OPEN_PALM): Cả 2 tay mở để Phanh (2 tay) hoặc lái thoải mái (1 tay)
        - Nắm chặt (FIST): Phanh ở chế độ 1 tay; nắm vô lăng tự nhiên ở 2 tay
        - Giơ 1 ngón trỏ (INDEX_POINT - Trỏ duỗi thẳng, 3 ngón còn lại gập): Kích hoạt Nitro
        - Chữ V (V_SIGN - Trỏ + Giữa duỗi thẳng, Áp út + Út gập): Dùng Item
        - Cầm lái tự nhiên (GRIP)
        """
        wrist = landmarks[0]

        # Kiểm tra 4 ngón: Trỏ (8), Giữa (12), Áp út (16), Út (20)
        finger_tips = [8, 12, 16, 20]
        finger_pips = [6, 10, 14, 18]
        finger_mcps = [5, 9, 13, 17]

        extended_count = 0
        curled_count = 0

        dist_tip_wrist_list = []
        dist_pip_wrist_list = []

        for tip_idx, pip_idx, mcp_idx in zip(finger_tips, finger_pips, finger_mcps):
            tip = landmarks[tip_idx]
            pip = landmarks[pip_idx]
            mcp = landmarks[mcp_idx]

            dist_tip_wrist = self._distance(tip, wrist)
            dist_pip_wrist = self._distance(pip, wrist)
            dist_tip_mcp = self._distance(tip, mcp)

            dist_tip_wrist_list.append(dist_tip_wrist)
            dist_pip_wrist_list.append(dist_pip_wrist)

            # Ngón tay duỗi thẳng: đầu ngón xa cổ tay hơn khớp PIP
            if dist_tip_wrist > dist_pip_wrist * 1.15:
                extended_count += 1
            # Ngón tay gập/cuộn: đầu ngón gần cổ tay hoặc khớp MCP
            elif dist_tip_wrist < dist_pip_wrist * 1.02 or dist_tip_mcp < 0.06:
                curled_count += 1

        index_ext_strong = dist_tip_wrist_list[0] > dist_pip_wrist_list[0] * 1.18
        middle_ext = dist_tip_wrist_list[1] > dist_pip_wrist_list[1] * 1.15
        middle_curl = dist_tip_wrist_list[1] < dist_pip_wrist_list[1] * 1.05
        ring_curl = dist_tip_wrist_list[2] < dist_pip_wrist_list[2] * 1.05
        pinky_curl = dist_tip_wrist_list[3] < dist_pip_wrist_list[3] * 1.05

        # 1 ngón (Chỉ Trỏ): Trỏ duỗi rõ, Giữa/Áp út/Út gập -> tách biệt hoàn toàn với GRIP/FIST
        if index_ext_strong and middle_curl and ring_curl and pinky_curl:
            return HandPoseState.INDEX_POINT

        # 2 ngón chữ V (V-Sign / Peace Sign): Trỏ + Giữa duỗi thẳng, Áp út + Út gập
        if index_ext_strong and middle_ext and ring_curl and pinky_curl:
            return HandPoseState.V_SIGN

        if extended_count >= 4:
            return HandPoseState.OPEN_PALM
        elif curled_count >= 4:
            return HandPoseState.FIST
        else:
            return HandPoseState.GRIP

    def process(self, hands_landmarks, current_steering, comfort_mode=False):
        """
        Nhận diện cử chỉ tối ưu cho lái vô lăng:
        - Chế độ 2 tay:
          + Lái xe: Nắm hờ / Nắm chặt tự nhiên (GRIP/FIST) đều KHÔNG kích hoạt nhầm.
          + PHANH (Brake): Cả 2 tay cùng xòe mở (OPEN_PALM + OPEN_PALM).
          + NITRO: Xòe 1 trong 2 tay (OPEN_PALM một bên, bên còn lại nắm/khum).
          + DÙNG ITEM: Giơ 1 ngón trỏ ở 1 trong 2 tay (INDEX_POINT).
        - Chế độ 1 tay (Comfort Mode):
          + Lái xe: Khum/mở tay lắc trái-phải (GRIP/OPEN_PALM).
          + PHANH (Brake): Nắm chặt tay (FIST).
          + NITRO: Giơ 1 ngón trỏ (INDEX_POINT).
          + DÙNG ITEM: Giơ 2 ngón chữ V (V_SIGN).
        """
        now = time.time()
        min_hold = self.calib.data.get("min_gesture_hold_sec", 0.08)
        cooldown = self.calib.data.get("gesture_cooldown_sec", 0.25)

        throttle = 1.0 if self.calib.data.get("auto_throttle", True) else 0.0
        brake = 0.0
        drift = False
        self.is_drifting = False

        if len(hands_landmarks) < 2:
            if comfort_mode and len(hands_landmarks) == 1:
                shape = self.analyze_hand_shape(
                    hands_landmarks[0],
                    (hands_landmarks[0][0].x, hands_landmarks[0][0].y)
                )

                # One-hand Comfort gestures:
                # FIST = Brake, INDEX_POINT = Nitro, V_SIGN = Use Item, GRIP/OPEN_PALM = Steer.
                if shape == HandPoseState.FIST:
                    self.is_braking = True
                    self.nitro_gesture_start_time = 0.0
                    self.item_gesture_start_time = 0.0
                    self.nitro_armed = True
                    self.item_armed = True
                    self.current_gesture_name = "PHANH (NAM TAY)"
                    return 0.0, 1.0, self.nitro_press_id, self.item_press_id, False

                self.is_braking = False

                if shape == HandPoseState.INDEX_POINT:
                    if self.nitro_gesture_start_time == 0.0:
                        self.nitro_gesture_start_time = now
                    hold_time = now - self.nitro_gesture_start_time
                    if hold_time >= min_hold and self.nitro_armed and (now - self.last_nitro_trigger_time >= cooldown):
                        self.nitro_press_id += 1
                        self.nitro_armed = False
                        self.last_nitro_trigger_time = now
                        self.current_gesture_name = f"NITRO! (1 NGON TRO #{self.nitro_press_id})"
                    elif not self.nitro_armed:
                        self.current_gesture_name = f"GIU NITRO (#{self.nitro_press_id})"
                    else:
                        self.current_gesture_name = "CHUAN BI NITRO (1 NGON TRO)"
                else:
                    self.nitro_armed = True
                    self.nitro_gesture_start_time = 0.0

                if shape == HandPoseState.V_SIGN:
                    if self.item_gesture_start_time == 0.0:
                        self.item_gesture_start_time = now
                    hold_time = now - self.item_gesture_start_time
                    if hold_time >= min_hold and self.item_armed and (now - self.last_item_trigger_time >= cooldown):
                        self.item_press_id += 1
                        self.item_armed = False
                        self.last_item_trigger_time = now
                        self.current_gesture_name = f"DUNG ITEM! (CHU V #{self.item_press_id})"
                    elif not self.item_armed:
                        self.current_gesture_name = f"GIU ITEM (#{self.item_press_id})"
                    else:
                        self.current_gesture_name = "CHUAN BI ITEM (CHU V)"
                else:
                    self.item_armed = True
                    self.item_gesture_start_time = 0.0

                if shape != HandPoseState.INDEX_POINT and shape != HandPoseState.V_SIGN:
                    self.current_gesture_name = "LAI 1 TAY (COMFORT)"
                return throttle, 0.0, self.nitro_press_id, self.item_press_id, False

            self.is_braking = False
            self.nitro_armed = True
            self.item_armed = True
            self.nitro_gesture_start_time = 0.0
            self.item_gesture_start_time = 0.0
            self.current_gesture_name = "MAT DAU TAY (TRACKING LOST)"
            return 0.0, 0.0, self.nitro_press_id, self.item_press_id, False

        # Xác định tay trái và tay phải theo tọa độ x (sau khi đã lật gương)
        if hands_landmarks[0][0].x < hands_landmarks[1][0].x:
            left_lm, right_lm = hands_landmarks[0], hands_landmarks[1]
        else:
            left_lm, right_lm = hands_landmarks[1], hands_landmarks[0]

        left_shape = self.analyze_hand_shape(left_lm, (left_lm[0].x, left_lm[0].y))
        right_shape = self.analyze_hand_shape(right_lm, (right_lm[0].x, right_lm[0].y))

        # -------------------------------------------------------------
        # QUY TẮC ƯU TIÊN 1: PHANH (CẢ HAI TAY ĐỀU XÒE MỞ)
        # -------------------------------------------------------------
        if left_shape == HandPoseState.OPEN_PALM and right_shape == HandPoseState.OPEN_PALM:
            self.is_braking = True
            throttle = 0.0
            brake = 1.0
            self.current_gesture_name = "PHANH XE (CA 2 TAY XOE)"
            self.nitro_gesture_start_time = 0.0
            self.item_gesture_start_time = 0.0
            return throttle, brake, self.nitro_press_id, self.item_press_id, False

        self.is_braking = False

        # -------------------------------------------------------------
        # QUY TẮC ƯU TIÊN 2: NITRO (XÒE 1 TRONG 2 TAY, TAY KIA KHÔNG XÒE)
        # -------------------------------------------------------------
        one_hand_open = (left_shape == HandPoseState.OPEN_PALM) != (right_shape == HandPoseState.OPEN_PALM)
        if one_hand_open:
            if self.nitro_gesture_start_time == 0.0:
                self.nitro_gesture_start_time = now

            hold_time = now - self.nitro_gesture_start_time
            if hold_time >= min_hold and self.nitro_armed and (now - self.last_nitro_trigger_time >= cooldown):
                self.nitro_press_id += 1
                self.nitro_armed = False
                self.last_nitro_trigger_time = now
                self.current_gesture_name = f"KICH HOAT NITRO! (XOE 1 TAY #{self.nitro_press_id})"
            elif not self.nitro_armed:
                self.current_gesture_name = f"GIU NITRO (#{self.nitro_press_id})"
            else:
                self.current_gesture_name = "CHUAN BI NITRO (XOE 1 TAY...)"
        else:
            self.nitro_armed = True
            self.nitro_gesture_start_time = 0.0

        # -------------------------------------------------------------
        # QUY TẮC ƯU TIÊN 3: DÙNG VẬT PHẨM (GIƠ 1 NGÓN TRỎ Ở 1 TRONG 2 TAY)
        # -------------------------------------------------------------
        has_index_point = (
            left_shape == HandPoseState.INDEX_POINT
            or right_shape == HandPoseState.INDEX_POINT
        )
        if has_index_point:
            if self.item_gesture_start_time == 0.0:
                self.item_gesture_start_time = now

            hold_time = now - self.item_gesture_start_time
            if hold_time >= min_hold and self.item_armed and (now - self.last_item_trigger_time >= cooldown):
                self.item_press_id += 1
                self.item_armed = False
                self.last_item_trigger_time = now
                self.current_gesture_name = f"DUNG ITEM! (1 NGON TRO #{self.item_press_id})"
            elif not self.item_armed:
                self.current_gesture_name = f"GIU ITEM (#{self.item_press_id})"
            else:
                self.current_gesture_name = "CHUAN BI ITEM (1 NGON TRO...)"
        else:
            self.item_armed = True
            self.item_gesture_start_time = 0.0

        # Lái xe bình thường: nắm hờ/nắm chặt hoặc thả tay tự nhiên đều lái mượt
        if not one_hand_open and not has_index_point:
            self.current_gesture_name = "DANG LAI XE (CAM VO LANG)"

        return throttle, brake, self.nitro_press_id, self.item_press_id, drift
