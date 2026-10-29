"""ONNX ensemble for words_v4. Mirrors Ensemble in D:\\Do_An words_v4/infer/realtime_words.py:
mean of the models' logits, divided by the calibrated temperature."""
import json
import os

import numpy as np
import onnxruntime as ort

# Same as words_v4/config.yaml infer.onnx_threads.
ONNX_THREADS = 2


def _read_json(path):
    with open(path, encoding="utf-8") as f:
        return json.load(f)


class WordsEnsemble:
    def __init__(self, model_dir, threads=ONNX_THREADS):
        calibration = _read_json(os.path.join(model_dir, "calibration.json"))
        labels = _read_json(os.path.join(model_dir, "labels.json"))
        options = ort.SessionOptions()
        options.intra_op_num_threads = threads
        # File naming rule of words_v4 train/export_onnx.onnx_name: "finetune_seed0" -> signnet_seed0.onnx.
        self._sessions = [
            ort.InferenceSession(os.path.join(model_dir, f"signnet_{name.removeprefix('finetune_')}.onnx"),
                                 options, providers=["CPUExecutionProvider"])
            for name in calibration["models"]]
        self.temperature = float(calibration["temperature"])
        self.labels = list(labels["labels"])
        self.none_index = int(labels["other_idx"])
        self.none_label = self.labels[self.none_index]
        self.labels_version = int(labels["version"])
        self.thresholds = {k: float(v) for k, v in calibration["thresholds"].items()}
        self.confusers = {k: list(v) for k, v in calibration["confusers"].items()}

    def logits(self, feats):
        """feats (T, F) from features.raw_to_feats -> temperature-scaled logits (num_labels,)."""
        x = np.asarray(feats, np.float32)[None]
        mask = np.ones(x.shape[:2], np.float32)
        z = np.mean([s.run(None, {"x": x, "mask": mask})[0][0] for s in self._sessions], 0)
        return z / self.temperature
