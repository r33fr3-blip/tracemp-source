// Passive spawn observer: does not create vehicles or call plate natives.
(() => {
    'use strict';
    if (globalThis.__vehicleSpawnLogV1) return;
    globalThis.__vehicleSpawnLogV1 = true;
    const names = ['sultan', 'adder', 'm5comp', '12cilindri', 'q8'];
    const models = new Map(names.map(name => [Number(mp.game.joaat(name)) >>> 0, name]));
    const state = { version: 3, variant: 'vehicle-observer-q8-physics', session: Date.now().toString(36), events: [] };
    const tracked = new Map(), loaded = new Map();
    let lastPoll = Date.now(), lastFlush = 0, lastSummary = 0;
    function record(stage, details = {}) {
        const event = { at: new Date().toISOString(), stage, ...details };
        state.events.push(event);
        if (state.events.length > 300) state.events.splice(0, state.events.length - 300);
        try { mp.console.logInfo('[VEH-SPAWN] ' + JSON.stringify(event), true, false); } catch (_) {}
        // Persist each transition before returning to the engine; no periodic disk writes when idle.
        try { mp.storage.data.vehicle_spawn_log_v1 = state; mp.storage.flush(); lastFlush = Date.now(); } catch (_) {}
    }
    function snapshot(entity) {
        if (!entity || entity.type !== 'vehicle') return null;
        const model = Number(entity.model) >>> 0;
        if (!models.has(model)) return null;
        if (!entity.handle && model !== 488929743 && entity.dimension !== mp.players.local.dimension) return null;
        // Deliberately avoid numberPlate/getNumberPlateText while diagnosing a native error.
        return { name: models.get(model), model, remoteId: entity.remoteId, handle: entity.handle, dimension: entity.dimension };
    }
    function observe(entity, stage) {
        try {
            const value = snapshot(entity); if (!value) return;
            const key = String(value.remoteId) + ':' + value.model;
            const old = tracked.get(key);
            const signature = JSON.stringify(value);
            if (stage === 'entityStreamOut') { record(stage, value); tracked.delete(key); return; }
            if (!old || old.signature !== signature || stage === 'entityStreamIn') {
                record(stage, value);
                tracked.set(key, { signature, value, firstSeen: old ? old.firstSeen : Date.now(), settled: old ? old.settled : false, seen: true });
            } else old.seen = true;
        } catch (error) { record('observer-error', { message: String(error.message || error).slice(0, 1000) }); }
    }
    for (const event of ['entityStreamIn', 'entityStreamOut']) mp.events.add(event, entity => observe(entity, event));
    for (const event of ['playerEnterVehicle', 'playerLeaveVehicle']) mp.events.add(event, entity => {
        try { const value = snapshot(entity); if (value) record(event, value); }
        catch (error) { record('observer-error', { message: String(error.message || error).slice(0, 1000) }); }
    });
    mp.events.add('playerReady', () => record('player-ready'));
    for (const event of ['uncaughtException', 'unhandledRejection']) mp.events.add(event, error => {
        record(event, { message: String(error && error.message || error).slice(0, 1500), stack: String(error && error.stack || '').slice(0, 3000) });
    });
    setInterval(() => {
        try {
            const now = Date.now();
            if (now - lastPoll > 2000) record('client-timer-gap', { milliseconds: now - lastPoll });
            lastPoll = now;
            for (const [hash, name] of models) {
                const value = !!mp.game.streaming.hasModelLoaded(hash);
                if (loaded.get(hash) !== value) { loaded.set(hash, value); record('model-loaded-state', { name, model: hash, loaded: value }); }
            }
            for (const entry of tracked.values()) entry.seen = false;
            mp.vehicles.forEach(entity => observe(entity, 'pool-observed'));
            for (const [key, entry] of tracked) {
                if (!entry.seen) { record('pool-removed', entry.value); tracked.delete(key); }
                else if (entry.value.handle && !entry.settled && now - entry.firstSeen >= 1500) {
                    entry.settled = true; record('alive-after-1500ms', entry.value);
                }
            }
            if (tracked.size && now - lastSummary >= 10000) {
                lastSummary = now; record('vehicle-summary', { vehicles: Array.from(tracked.values(), e => e.value).filter(v => v.handle).slice(0, 12), lastFlush });
            }
        } catch (error) { record('poll-error', { message: String(error.message || error).slice(0, 1000) }); }
    }, 250);
    record('logger-installed', { names, consoleFile: 'C:/RAGEMP/clientdata/console.txt', storageKey: 'vehicle_spawn_log_v1', plateNativeCalls: false });
})();
