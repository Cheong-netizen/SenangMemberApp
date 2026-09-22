window.addAppointmentIdToInput = function (shortCode) {
    const input = document.getElementById('chat-user-input');
    if (!shortCode || !input || input.disabled) return;

    const selectedCodes = input.value.split(',').map(code => code.trim()).filter(Boolean);
    if (!selectedCodes.some(code => code.toLowerCase() === shortCode.toLowerCase())) {
        selectedCodes.push(shortCode);
        input.value = selectedCodes.join(', ');
        input.dispatchEvent(new Event('input', { bubbles: true }));
        input.dispatchEvent(new Event('change', { bubbles: true }));
    }

    input.focus();
};

document.addEventListener('click', function (event) {
    const button = event.target.closest('.btn-add-appt');
    if (!button) return;

    const shortCode = button.dataset.appointmentShortCode;
    window.addAppointmentIdToInput(shortCode);
});

window.chatScroll = {
    initialize(containerId, buttonId) {
        const container = document.getElementById(containerId);
        const button = document.getElementById(buttonId);
        if (!container || !button) return false;

        if (container.__chatScrollHandler) {
            container.removeEventListener('scroll', container.__chatScrollHandler);
        }

        const updateButton = () => {
            const distanceFromBottom =
                container.scrollHeight - container.scrollTop - container.clientHeight;
            button.classList.toggle('visible', distanceFromBottom > 96);
        };

        container.__chatScrollHandler = updateButton;
        container.addEventListener('scroll', updateButton, { passive: true });
        updateButton();
        return true;
    },

    scrollToBottom(containerId, smooth) {
        const container = document.getElementById(containerId);
        if (!container) return;

        container.scrollTo({
            top: container.scrollHeight,
            behavior: smooth ? 'smooth' : 'auto'
        });
    }
};

window.audioRecorder = (() => {
    let mediaRecorder;
    let mediaStream;
    let audioChunks = [];

    const stopTracks = () => {
        mediaStream?.getTracks().forEach(track => track.stop());
        mediaStream = undefined;
    };

    const getSupportedMimeType = () => {
        if (typeof MediaRecorder === 'undefined' || typeof MediaRecorder.isTypeSupported !== 'function') {
            return undefined;
        }

        return [
            'audio/webm;codecs=opus',
            'audio/webm',
            'audio/mp4'
        ].find(mimeType => MediaRecorder.isTypeSupported(mimeType));
    };

    return {
        async start() {
            if (mediaRecorder?.state === 'recording') {
                return true;
            }

            if (!navigator.mediaDevices?.getUserMedia || typeof MediaRecorder === 'undefined') {
                return false;
            }

            try {
                mediaStream = await navigator.mediaDevices.getUserMedia({ audio: true });
                audioChunks = [];

                const mimeType = getSupportedMimeType();
                mediaRecorder = mimeType
                    ? new MediaRecorder(mediaStream, { mimeType })
                    : new MediaRecorder(mediaStream);

                mediaRecorder.addEventListener('dataavailable', event => {
                    if (event.data.size > 0) {
                        audioChunks.push(event.data);
                    }
                });

                mediaRecorder.start();
                return true;
            } catch {
                stopTracks();
                mediaRecorder = undefined;
                return false;
            }
        },

        async stopAndGetBase64() {
            if (!mediaRecorder || mediaRecorder.state === 'inactive') {
                stopTracks();
                mediaRecorder = undefined;
                return '';
            }

            return new Promise(resolve => {
                const recorder = mediaRecorder;
                let isSettled = false;

                const finish = value => {
                    if (isSettled) return;
                    isSettled = true;
                    clearTimeout(stopTimeout);
                    cleanup();
                    resolve(value);
                };

                const handleStop = async () => {
                    try {
                        const mimeType = recorder.mimeType || audioChunks[0]?.type || 'audio/webm';
                        const apiMimeType = mimeType.split(';', 1)[0].trim().toLowerCase() || 'audio/webm';
                        const blob = new Blob(audioChunks, { type: mimeType });
                        const base64Data = await new Promise((resolveData, reject) => {
                            const reader = new FileReader();
                            reader.onloadend = () => resolveData(reader.result?.toString().split(',')[1] ?? '');
                            reader.onerror = reject;
                            reader.readAsDataURL(blob);
                        });

                        // The API uses new MediaTypeHeaderValue(mimeType), which accepts
                        // the media type but rejects recorder parameters such as
                        // ";codecs=opus". The bytes remain WebM/Opus; only the HTTP
                        // content-type value sent to the API is normalized.
                        finish(JSON.stringify({ base64Data, mimeType: apiMimeType }));
                    } catch {
                        finish('');
                    }
                };

                const handleError = () => {
                    finish('');
                };

                const cleanup = () => {
                    recorder.removeEventListener('stop', handleStop);
                    recorder.removeEventListener('error', handleError);
                    stopTracks();
                    if (mediaRecorder === recorder) {
                        mediaRecorder = undefined;
                    }
                    audioChunks = [];
                };

                // Some browsers occasionally fail to emit "stop". Never leave the
                // Blazor UI awaiting this promise indefinitely.
                const stopTimeout = setTimeout(() => finish(''), 10000);

                recorder.addEventListener('stop', handleStop);
                recorder.addEventListener('error', handleError);

                try {
                    recorder.requestData();
                } catch {
                    // Some MediaRecorder implementations do not support an
                    // explicit data flush; stopping still emits the final data.
                }

                try {
                    recorder.stop();
                } catch {
                    finish('');
                }
            });
        }
    };
})();

window.applyThemeStyles = function (color) {
    const themeClasses = [
        "theme-default", "theme-blue", "theme-green", "theme-orange", "theme-yellow",
        "theme-purple", "theme-pink", "theme-teal", "theme-brown", "theme-slate"
    ];
    if (document.body) {
        document.body.classList.remove(...themeClasses);
    }

    const themeClassMap = {
        "#b04e64": "theme-default",
        "#2196f3": "theme-blue",
        "#4caf50": "theme-green",
        "#ff6b35": "theme-orange",
        "#e8a317": "theme-yellow",
        "#8e5a7a": "theme-purple",
        "#d87093": "theme-pink",
        "#008080": "theme-teal",
        "#795548": "theme-brown",
        "#607d8b": "theme-slate"
    };

    const targetClass = (color && themeClassMap[color.toLowerCase()]) ? themeClassMap[color.toLowerCase()] : "theme-default";
    if (document.body) {
        document.body.classList.add(targetClass);
    }

    window.applyCssVariables(color);
};

window.applyCssVariables = function (color) {
    if (!color) return;
    document.documentElement.style.setProperty('--color-primary', color);
};


window.senangVersionChecker = (() => {
    const STORAGE_KEY = 'senang_web_version';
    const DEFAULT_JSON_URL = 'https://raw.githubusercontent.com/EBI-Softwares/appsVersion/main/SenangMemberApp.json';

    const compareVersions = (v1, v2) => {
        if (!v1 || !v2) return 0;
        const p1 = String(v1).trim().split('.');
        const p2 = String(v2).trim().split('.');
        const maxLen = Math.max(p1.length, p2.length);
        for (let i = 0; i < maxLen; i++) {
            const num1 = i < p1.length && !isNaN(parseInt(p1[i], 10)) ? parseInt(p1[i], 10) : 0;
            const num2 = i < p2.length && !isNaN(parseInt(p2[i], 10)) ? parseInt(p2[i], 10) : 0;
            if (num1 !== num2) {
                return num1 > num2 ? 1 : -1;
            }
        }
        return 0;
    };

    const clearBrowserCache = async () => {
        console.log('[VersionChecker] Clearing browser cache...');
        if (typeof window !== 'undefined' && 'caches' in window) {
            try {
                const keys = await window.caches.keys();
                await Promise.all(keys.map(key => window.caches.delete(key)));
                console.log('[VersionChecker] Cleared CacheStorage keys:', keys);
            } catch (err) {
                console.warn('[VersionChecker] Error clearing CacheStorage:', err);
            }
        }

        if (typeof navigator !== 'undefined' && 'serviceWorker' in navigator) {
            try {
                const registrations = await navigator.serviceWorker.getRegistrations();
                await Promise.all(registrations.map(reg => reg.unregister()));
                console.log('[VersionChecker] Unregistered Service Workers count:', registrations.length);
            } catch (err) {
                console.warn('[VersionChecker] Error unregistering service workers:', err);
            }
        }
    };

    const clearCacheAndReload = async (newVersion) => {
        try {
            await clearBrowserCache();

            if (newVersion) {
                localStorage.setItem(STORAGE_KEY, String(newVersion).trim());
            }

            const url = new URL(window.location.href);
            url.searchParams.set('_v', newVersion || Date.now().toString());
            url.searchParams.set('_t', Date.now().toString());
            console.log('[VersionChecker] Reloading to apply update:', url.toString());
            window.location.replace(url.toString());
        } catch (err) {
            console.error('[VersionChecker] Failed during clearCacheAndReload:', err);
            window.location.reload();
        }
    };

    const checkOnStartup = async (jsonUrl) => {
        try {
            if (typeof window === 'undefined' || !window.localStorage) return;

            const url = (jsonUrl || DEFAULT_JSON_URL) + `?t=${Date.now()}`;
            const controller = new AbortController();
            const timeoutId = setTimeout(() => controller.abort(), 5000);

            const response = await fetch(url, {
                cache: 'no-store',
                headers: { 'Cache-Control': 'no-cache' },
                signal: controller.signal
            });
            clearTimeout(timeoutId);

            if (!response.ok) return;

            const data = await response.json();
            const latestWebVersion = data && data.web_latest_version ? String(data.web_latest_version).trim() : '';
            if (!latestWebVersion) return;

            const storedVersion = localStorage.getItem(STORAGE_KEY);
            console.log(`[VersionChecker] Stored: ${storedVersion}, Latest: ${latestWebVersion}`);

            if (!storedVersion) {
                localStorage.setItem(STORAGE_KEY, latestWebVersion);
            } else if (compareVersions(latestWebVersion, storedVersion) > 0) {
                console.log(`[VersionChecker] Newer web version available: ${latestWebVersion} (cached: ${storedVersion}). Clearing cache...`);
                await clearCacheAndReload(latestWebVersion);
            }
        } catch (err) {
            console.warn('[VersionChecker] Check on startup failed:', err);
        }
    };

    return {
        compareVersions,
        clearBrowserCache,
        clearCacheAndReload,
        checkOnStartup,
        getStoredVersion: () => localStorage.getItem(STORAGE_KEY)
    };
})();

