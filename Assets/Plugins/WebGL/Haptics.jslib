mergeInto(LibraryManager.library, {
    VibrateMs: function (ms) {
        try {
            if (typeof navigator !== "undefined" && typeof navigator.vibrate === "function" && ms > 0) {
                navigator.vibrate(ms);
            }
        } catch (e) {
            // Silently ignore unsupported or user-gesture-blocked vibration calls
        }
    },

    VibratePattern: function (firstMs, pauseMs, secondMs) {
        try {
            if (typeof navigator !== "undefined" && typeof navigator.vibrate === "function") {
                navigator.vibrate([firstMs, pauseMs, secondMs]);
            }
        } catch (e) {
            // Silently ignore unsupported or user-gesture-blocked vibration calls
        }
    }
});
