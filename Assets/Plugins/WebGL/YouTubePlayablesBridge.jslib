mergeInto(LibraryManager.library, {
    YTPlayables_IsSdkAvailable: function () {
        try {
            if (typeof window !== 'undefined' && window.ytgame && window.ytgame.IN_PLAYABLES_ENV) {
                return 1;
            }
        } catch (e) {}
        return 0;
    },

    YTPlayables_FirstFrameReady: function () {
        try {
            if (typeof window !== 'undefined' && window.ytgame && window.ytgame.game && typeof window.ytgame.game.firstFrameReady === 'function') {
                window.ytgame.game.firstFrameReady();
            }
        } catch (e) {
            console.warn('[TinyAlchemist] firstFrameReady warning:', e);
        }
    },

    YTPlayables_GameReady: function () {
        try {
            if (typeof window !== 'undefined' && window.ytgame && window.ytgame.game && typeof window.ytgame.game.gameReady === 'function') {
                window.ytgame.game.gameReady();
            }
        } catch (e) {
            console.warn('[TinyAlchemist] gameReady warning:', e);
        }
    },

    YTPlayables_SendScore: function (scoreVal) {
        try {
            if (typeof window !== 'undefined' && window.ytgame && window.ytgame.engagement && typeof window.ytgame.engagement.sendScore === 'function') {
                window.ytgame.engagement.sendScore({ value: scoreVal });
            }
        } catch (e) {
            console.warn('[TinyAlchemist] sendScore warning:', e);
        }
    },

    YTPlayables_SaveData: function (jsonPtr) {
        var jsonStr = UTF8ToString(jsonPtr);
        try {
            if (typeof window !== 'undefined' && window.localStorage) {
                try {
                    window.localStorage.setItem('tiny_alchemist_save_v1', jsonStr);
                } catch (storageErr) {}
            }
            if (typeof window !== 'undefined' && window.ytgame && window.ytgame.game && typeof window.ytgame.game.saveData === 'function') {
                var savePromise = window.ytgame.game.saveData(jsonStr);
                if (savePromise && typeof savePromise.catch === 'function') {
                    savePromise.catch(function (err) {
                        console.warn('[TinyAlchemist] ytgame.saveData rejected:', err);
                    });
                }
            }
        } catch (e) {
            console.warn('[TinyAlchemist] saveData warning:', e);
        }
    },

    YTPlayables_InitCallbacks: function (gameObjectNamePtr) {
        var goName = UTF8ToString(gameObjectNamePtr);
        try {
            if (typeof window !== 'undefined' && window.ytgame) {
                if (window.ytgame.system) {
                    if (typeof window.ytgame.system.onPause === 'function') {
                        window.ytgame.system.onPause(function () {
                            SendMessage(goName, 'OnPlayablesPause', '');
                        });
                    }
                    if (typeof window.ytgame.system.onResume === 'function') {
                        window.ytgame.system.onResume(function () {
                            SendMessage(goName, 'OnPlayablesResume', '');
                        });
                    }
                    if (typeof window.ytgame.system.onAudioEnabledChange === 'function') {
                        window.ytgame.system.onAudioEnabledChange(function (isEnabled) {
                            SendMessage(goName, 'OnPlayablesAudioChanged', isEnabled ? '1' : '0');
                        });
                    }
                    if (typeof window.ytgame.system.isAudioEnabled === 'function') {
                        var audioCheck = window.ytgame.system.isAudioEnabled();
                        if (audioCheck && typeof audioCheck.then === 'function') {
                            audioCheck.then(function (enabled) {
                                SendMessage(goName, 'OnPlayablesAudioChanged', enabled ? '1' : '0');
                            }).catch(function () {});
                        } else if (typeof audioCheck === 'boolean') {
                            SendMessage(goName, 'OnPlayablesAudioChanged', audioCheck ? '1' : '0');
                        }
                    }
                    if (typeof window.ytgame.system.getLanguage === 'function') {
                        var langPromise = window.ytgame.system.getLanguage();
                        if (langPromise && typeof langPromise.then === 'function') {
                            langPromise.then(function (langCode) {
                                if (langCode) {
                                    SendMessage(goName, 'OnPlayablesLanguageDetected', String(langCode));
                                }
                            }).catch(function () {});
                        }
                    }
                }
                if (window.ytgame.game && typeof window.ytgame.game.loadData === 'function') {
                    window.ytgame.game.loadData().then(function (data) {
                        if (data && data.length > 0) {
                            SendMessage(goName, 'OnPlayablesDataLoaded', data);
                        }
                    }).catch(function (err) {
                        console.warn('[TinyAlchemist] loadData error:', err);
                    });
                }
            } else if (typeof window !== 'undefined' && window.localStorage) {
                try {
                    var localBackup = window.localStorage.getItem('tiny_alchemist_save_v1');
                    if (localBackup && localBackup.length > 0) {
                        SendMessage(goName, 'OnPlayablesDataLoaded', localBackup);
                    }
                } catch (storageErr) {}
            }
        } catch (e) {
            console.warn('[TinyAlchemist] InitCallbacks warning:', e);
        }
    }
});
