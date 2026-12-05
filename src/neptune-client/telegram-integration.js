// Account identity and API credentials are owned by the server resource.
(() => {
    'use strict';
    if (globalThis.__traceTelegramClient) return;
    globalThis.__traceTelegramClient = true;
    mp.events.add('trace.telegram.request', (json) => {
        if (typeof json === 'string' && json.length <= 2048) mp.events.callRemote('trace.telegram.request', json);
    });
    mp.events.add('trace.telegram.response', (json) => {
        if (typeof json !== 'string' || json.length > 12000) return;
        // emmit is the existing game's CEF execution helper. Serialize as JS data, never code.
        mp.gui.emmit('window.traceTelegramUi && window.traceTelegramUi.apply(' + JSON.stringify(json) + ')');
    });
})();
