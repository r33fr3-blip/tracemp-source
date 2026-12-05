// Diagnostic only: local M3, no server-owned tuning or plate assignment.
(() => {
    if (globalThis.__m3LocalIsolationV1) return;
    globalThis.__m3LocalIsolationV1 = true;

    let active = false, localVehicle = null;
    const state = { version: 2, events: [] };
    function record(stage, details = {}) {
        state.events.push({ at: new Date().toISOString(), stage, model: state.model, ...details });
        if (state.events.length > 32) state.events.shift();
        try { mp.storage.data.m3_local_isolation = state; mp.storage.flush(); } catch (_) {}
        try { mp.console.logInfo('[M3-LOCAL-TEST] ' + JSON.stringify(state.events[state.events.length - 1]), true, false); } catch (_) {}
    }
    const chat = message => mp.gui.chat.push('[Test local] ' + message);
    mp.events.add('playerCommand', command => {
        const cmd = String(command).trim().replace(/^\//, '').toLowerCase();
        if (!['testm3local', 'teststocklocal'].includes(cmd)) return;
        const MODEL = cmd === 'teststocklocal' ? 3078201489 : 2193783305;

        if (active) { chat('Testul este deja in curs.'); return; }
        active = true; state.model = MODEL;
        record('before-request-model');
        try { mp.game.streaming.requestModel(MODEL); record('request-model-returned'); }
        catch (error) { active = false; record('request-error', { message: String(error.message || error) }); return; }
        const started = Date.now();
        const timer = setInterval(() => {
            try {
                if (!mp.game.streaming.hasModelLoaded(MODEL)) {
                    if (Date.now() - started > 15000) { clearInterval(timer); active = false; record('model-load-timeout'); chat('Modelul nu s-a incarcat in 15 secunde.'); }
                    return;
                }
                clearInterval(timer);
                record('model-loaded');
                const p = mp.players.local.position;
                const position = new mp.Vector3(p.x + 4, p.y, p.z + 0.5);
                record('before-local-create');
                localVehicle = mp.vehicles.new(MODEL, position, { heading: 0, dimension: mp.players.local.dimension });
                record('local-create-returned', { handle: localVehicle && localVehicle.handle });
                chat((MODEL === 2193783305 ? 'M3' : 'Adder') + ' local creat. Asteapta 5 secunde si spune daca apare.');
                setTimeout(() => { active = false; record('alive-after-5s', { handle: localVehicle && localVehicle.handle }); }, 5000);
            } catch (error) { clearInterval(timer); active = false; record('local-create-error', { message: String(error.message || error) }); chat(String(error.message || error)); }
        }, 100);
    });
})();


