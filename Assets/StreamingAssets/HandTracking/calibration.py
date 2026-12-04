import os
import sys
import json

BASE_DIR = (
    os.path.dirname(os.path.abspath(sys.executable))
    if getattr(sys, "frozen", False)
    else os.path.dirname(os.path.abspath(__file__))
)
DEFAULT_CALIBRATION_FILE = os.path.join(BASE_DIR, "calibration.json")

DEFAULT_SETTINGS = {
    "neutral_angle_deg": 0.0,
    "neutral_distance": 0.35,
    "neutral_center_x": 0.5,
    "neutral_center_y": 0.5,
    "neutral_hand_x": 0.5,
    "neutral_hand_y": 0.5,
    "comfort_neutral_x": 0.5,
    "comfort_neutral_y": 0.5,
    "dead_zone_deg": 10.5,
    "max_steering_angle_deg": 40.0,
    "invert_steering": False,
    "auto_throttle": True,
    "steering_smoothing": 0.50,
    "steering_angle_smoothing": 0.55,
    "steering_curve_exponent": 1.15,
    "tracking_grace_sec": 0.22,
    "tracking_return_speed": 4.5,
    "comfort_mode": False,
    "comfort_dead_zone_x": 0.06,
    "comfort_max_offset_x": 0.28,
    "comfort_curve_exponent": 1.0,
    "comfort_steering_gain": 1.15,
    "comfort_smoothing": 0.55,
    "player_lock_enabled": True,
    "player_lock_center_radius": 0.36,
    "player_lock_distance_tolerance": 0.80,
    "player_lock_hand_radius": 0.60,
    "player_lock_calibrated": False,
    "min_gesture_hold_sec": 0.16,
    "gesture_cooldown_sec": 0.35
}

class CalibrationManager:
    def __init__(self, filepath=DEFAULT_CALIBRATION_FILE):
        self.filepath = filepath
        self.data = dict(DEFAULT_SETTINGS)
        self.load()
        
        # Calibration sampling state
        self.is_calibrating = False
        self.sample_count = 0
        self.max_samples = 30
        self.accumulated_angle = 0.0
        self.accumulated_distance = 0.0
        self.accumulated_center_x = 0.0
        self.accumulated_center_y = 0.0
        self.accumulated_hand_x = 0.0
        self.accumulated_hand_y = 0.0
        self.calibration_mode = "two_hand"
        self.calibration_message = "Chưa hiệu chuẩn (dùng mặc định)"

    def load(self):
        if os.path.exists(self.filepath):
            try:
                with open(self.filepath, "r", encoding="utf-8") as f:
                    saved = json.load(f)
                    self.data.update(saved)
                self.calibration_message = f"Đã nạp hiệu chuẩn (Góc lệch: {self.data['neutral_angle_deg']:.1f}°)"
            except Exception as e:
                print(f"[Calibration] Lỗi khi nạp file hiệu chuẩn: {e}")

    def save(self):
        try:
            with open(self.filepath, "w", encoding="utf-8") as f:
                json.dump(self.data, f, indent=4, ensure_ascii=False)
            self.calibration_message = f"Đã lưu hiệu chuẩn: {self.data['neutral_angle_deg']:.1f}°"
            print(f"[Calibration] {self.calibration_message}")
        except Exception as e:
            print(f"[Calibration] Lỗi khi lưu file hiệu chuẩn: {e}")

    def reset_to_defaults(self):
        self.data = dict(DEFAULT_SETTINGS)
        self.save()
        self.calibration_message = "Đã đặt lại hiệu chuẩn mặc định (0.0°)"

    def start_calibration(self, mode="two_hand"):
        self.is_calibrating = True
        self.sample_count = 0
        self.accumulated_angle = 0.0
        self.accumulated_distance = 0.0
        self.accumulated_center_x = 0.0
        self.accumulated_center_y = 0.0
        self.accumulated_hand_x = 0.0
        self.accumulated_hand_y = 0.0
        self.calibration_mode = mode
        if mode == "comfort":
            self.calibration_message = "ĐANG HIỆU CHUẨN COMFORT: Giữ yên một tay ở vị trí lái tự nhiên..."
        else:
            self.calibration_message = "ĐANG HIỆU CHUẨN: Giữ yên hai tay ở tư thế tự nhiên..."

    def add_sample(self, raw_angle_deg, distance, center_x=None, center_y=None, hand_x=None, hand_y=None):
        if not self.is_calibrating:
            return False

        self.accumulated_angle += raw_angle_deg
        self.accumulated_distance += distance
        if center_x is not None:
            self.accumulated_center_x += center_x
        if center_y is not None:
            self.accumulated_center_y += center_y
        if hand_x is not None:
            self.accumulated_hand_x += hand_x
        if hand_y is not None:
            self.accumulated_hand_y += hand_y
        self.sample_count += 1

        if self.sample_count >= self.max_samples:
            avg_angle = self.accumulated_angle / self.sample_count
            avg_dist = self.accumulated_distance / self.sample_count
            # Comfort calibration only stores the single-hand anchor. Do not
            # overwrite the two-hand wheel distance with zero samples.
            if self.calibration_mode != "comfort":
                self.data["neutral_angle_deg"] = float(round(avg_angle, 2))
                self.data["neutral_distance"] = float(round(avg_dist, 3))
            if center_x is not None:
                self.data["neutral_center_x"] = float(round(self.accumulated_center_x / self.sample_count, 4))
            if center_y is not None:
                self.data["neutral_center_y"] = float(round(self.accumulated_center_y / self.sample_count, 4))
            if hand_x is not None:
                if self.calibration_mode == "comfort":
                    self.data["comfort_neutral_x"] = float(round(self.accumulated_hand_x / self.sample_count, 4))
                else:
                    self.data["neutral_hand_x"] = float(round(self.accumulated_hand_x / self.sample_count, 4))
            if hand_y is not None:
                if self.calibration_mode == "comfort":
                    self.data["comfort_neutral_y"] = float(round(self.accumulated_hand_y / self.sample_count, 4))
                else:
                    self.data["neutral_hand_y"] = float(round(self.accumulated_hand_y / self.sample_count, 4))
            self.data["player_lock_calibrated"] = True
            self.save()
            self.is_calibrating = False
            if self.calibration_mode == "comfort":
                self.calibration_message = f"COMFORT HOÀN TẤT: Vị trí tay trung hòa = {self.data['comfort_neutral_x']:.2f}"
            else:
                self.calibration_message = f"HIỆU CHUẨN HOÀN TẤT: Góc trung hòa = {self.data['neutral_angle_deg']:.1f}°"
            return True
        else:
            pct = int((self.sample_count / self.max_samples) * 100)
            self.calibration_message = f"ĐANG LẤY MẪU: {pct}% - Giữ yên tay..."
            return False

    def toggle_invert_steering(self):
        self.data["invert_steering"] = not self.data.get("invert_steering", False)
        self.save()
        return self.data["invert_steering"]

    def toggle_comfort_mode(self):
        self.data["comfort_mode"] = not self.data.get("comfort_mode", False)
        self.save()
        return self.data["comfort_mode"]
