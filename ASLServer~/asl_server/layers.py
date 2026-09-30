"""Custom layers — copied verbatim from D:\\Do_An\\src\\train_words.py so that
words_cnn.keras loads. Registered names must stay 'Custom>ClassName'."""
import keras


@keras.saving.register_keras_serializable()
class NormalizeInput(keras.layers.Layer):
    """Per-frame z-score normalization — position/scale invariant."""
    def call(self, x):
        mean = keras.ops.mean(x, axis=2, keepdims=True)
        std = keras.ops.std(x, axis=2, keepdims=True) + 1e-6
        return (x - mean) / std

    def get_config(self):
        return super().get_config()


@keras.saving.register_keras_serializable()
class DeltaFeatures(keras.layers.Layer):
    """Append frame-to-frame velocity. (B, T, F) -> (B, T, 2F)"""
    def call(self, x):
        delta = x[:, 1:, :] - x[:, :-1, :]
        pad = keras.ops.zeros_like(x[:, :1, :])
        return keras.ops.concatenate(
            [x, keras.ops.concatenate([pad, delta], axis=1)], axis=-1)

    def get_config(self):
        return super().get_config()


@keras.saving.register_keras_serializable()
class TemporalAttention(keras.layers.Layer):
    """Soft attention over time axis -> fixed-size context vector."""
    def __init__(self, **kwargs):
        super().__init__(**kwargs)
        self.score = keras.layers.Dense(1, use_bias=True)

    def call(self, x):
        w = keras.activations.softmax(self.score(x), axis=1)
        return keras.ops.sum(x * w, axis=1)

    def get_config(self):
        return super().get_config()
