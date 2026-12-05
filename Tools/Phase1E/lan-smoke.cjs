const net = require('node:net');
const { fork, spawn } = require('node:child_process');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const { setTimeout: sleep } = require('node:timers/promises');
const port = Number(process.argv[2]) || 27461;
const protocol = Number(process.env.GULLY_PROTOCOL || 2);

if (process.argv[3] === 'peer') {
    let socket, pending = Buffer.alloc(0), sequence = 0, room = '', incoming = Promise.resolve(), outgoing = Promise.resolve();
    let generation = 0;
    const moderate = process.argv[4] === 'moderate';
    const impaired = moderate || process.argv[4] === 'impaired';
    const delay = () => moderate ? 18 + Math.random() * 18 : 65 + Math.random() * 30;
    process.on('message', ({ command, ...message }) => {
        if (command === 'connect') {
            sequence = 0;
            room = message.room || '';
            const link = ++generation;
            socket = net.createConnection({ port, host: '127.0.0.1' });
            socket.setNoDelay(true);
            pending = Buffer.alloc(0);
            socket.on('connect', () => process.send({ type: 'connected' }));
            socket.on('error', error => process.send({ type: 'socketError', notice: error.message }));
            socket.on('data', chunk => {
                pending = Buffer.concat([pending, chunk]);
                while (pending.length >= 2 && pending.length >= pending.readUInt16BE() + 2) {
                    const size = pending.readUInt16BE();
                    const record = JSON.parse(pending.subarray(2, size + 2));
                    pending = pending.subarray(size + 2);
                    if (record.type === 'welcome') room = record.room;
                    if (impaired && record.type === 'snapshot' && Math.random() < 0.06) continue;
                    const due = Date.now() + (impaired ? delay() : 0);
                    incoming = incoming.then(async () => {
                        if (Date.now() < due) await sleep(due - Date.now());
                        if (link === generation) process.send(record);
                    });
                }
            });
        } else if (command === 'drop') {
            generation++;
            socket.destroy();
        } else {
            if (impaired && message.type === 'move' && !message.wave && !message.jump && Math.random() < 0.06) return;
            const data = Buffer.from(JSON.stringify({ version: protocol, room, sequence: ++sequence, ...message }));
            const header = Buffer.alloc(2);
            header.writeUInt16BE(data.length);
            const due = Date.now() + (impaired ? delay() : 0);
            const current = socket;
            outgoing = outgoing.then(async () => {
                if (Date.now() < due) await sleep(due - Date.now());
                if (!current.destroyed) current.write(Buffer.concat([header, data]));
            });
        }
    });
} else {
    const children = [];
    const report = [];
    const destination = process.argv[3];
    const moderate = process.argv.includes('--moderate');
    const impaired = moderate || process.argv.includes('--impaired');
    const captureFlag = process.argv.indexOf('--capture-match');
    let spectator;
    const log = line => { report.push(line); console.log(line); };
    function peer(label, applyImpairment = false) {
        const child = fork(__filename, [String(port), 'peer', applyImpairment ? (moderate ? 'moderate' : 'impaired') : 'normal']);
        const p = { child, label, messages: [], scores: [], snapshots: 0, snapshotBytes: 0, rtt: [] };
        children.push(p);
        child.on('message', record => {
            if (record.type === 'ping') p.send({ type: 'pong', nonce: record.nonce });
            else if (record.type === 'clock') p.rtt.push(record.delivery * 1000 / 60);
            else if (record.type === 'snapshot') {
                p.state = record;
                p.snapshots++;
                p.snapshotBytes += Buffer.byteLength(JSON.stringify(record)) + 2;
            }
            else {
                if (record.type === 'score') p.scores.push(record);
                p.messages.push(record);
            }
        });
        p.send = message => child.send(message);
        return p;
    }
    async function wait(check, label, timeout = 7000) {
        const expires = Date.now() + timeout;
        while (Date.now() < expires) {
            const value = check();
            if (value) return value;
            await sleep(12);
        }
        throw new Error('Timed out: ' + label);
    }
    function take(p, type) {
        const index = p.messages.findIndex(m => m.type === type);
        return index >= 0 && p.messages.splice(index, 1)[0];
    }
    async function connect(p, type, room, token) {
        p.send({ command: 'connect', room });
        await wait(() => {
            const error = take(p, 'socketError');
            if (error) throw new Error(p.label + ': ' + error.notice);
            return take(p, 'connected');
        }, p.label + ' socket');
        p.send({ type, token, name: 'Player ' + p.label });
        const welcome = await wait(() => take(p, 'welcome') || take(p, 'error'), p.label + ' admission');
        if (welcome.token) p.token = welcome.token;
        return welcome;
    }
    function avatar(p, id = p.id) {
        return p.state?.avatars?.find(a => a.id === id);
    }
    async function move(p, leg, target) {
        const axis = leg === 'x' ? 'x' : 'z';
        const started = Date.now();
        while (Date.now() - started < 22000) {
            const pos = avatar(p)?.position;
            if (!pos) { await sleep(40); continue; }
            const offset = target - pos[axis];
            if (Math.abs(offset) < 0.38) break;
            p.send({ type: 'move', [axis]: Math.sign(offset) * Math.min(1, Math.abs(offset)), sprint: Math.abs(offset) > 1.8 });
            await sleep(45);
        }
        p.send({ type: 'move' });
        assert.ok(Math.abs(avatar(p).position[axis] - target) < 0.6,
            p.label + ' reached ' + leg + '=' + target + ', actual ' + JSON.stringify(avatar(p).position));
    }
    const play = (p, match, delivery, kind, properties = {}, tick = p.state.tick) =>
        p.send({ type: 'play', match, tick, action: { delivery, kind, line: 0, power: 0.55, shot: 2, length: 2, ...properties } });
    const reply = (p, type) => wait(() => take(p, type), p.label + ' ' + type);

    async function attachSpectator(d, roster, code) {
        if (captureFlag < 0) return null;
        const capture = path.resolve(process.argv[captureFlag + 1]);
        const spectatorLog = path.join(capture, 'unity-spectator.log');
        fs.mkdirSync(capture, { recursive: true });
        fs.rmSync(spectatorLog, { force: true });
        d.send({ type: 'leave' });
        await wait(() => roster[0].state?.avatars?.length === 3, 'test seat freed');
        roster.pop();
        spectator = spawn(path.resolve(protocol === 1 ? 'Builds/Windows/Phase1E/GullyVerse.exe' : 'Builds/Windows/Phase1E-Validation/GullyVerse.exe'), [
            '-screen-width', '960', '-screen-height', '540', '-screen-fullscreen', '0', '-force-d3d11',
            '-job-worker-count', '2', '-gullyObserve', '-gullyWatch', '-gullyPort', String(port),
            '-gullyJoin', code, '-gullyCapture', path.join(capture, 'match.png'), '-gullyFrames', capture,
            '-logFile', spectatorLog
        ], { stdio: 'ignore' });
        let launchError;
        spectator.once('error', error => { launchError = error; });
        await wait(() => {
            if (launchError) throw launchError;
            if (spectator.exitCode != null) throw new Error('Unity spectator exited with ' + spectator.exitCode);
            return roster[0].state?.avatars?.length === 4;
        }, 'rendered spectator joined', 25000);
        log('PASS a visible Unity spectator replaced the fourth room seat.');
        return spectatorLog;
    }
    async function test() {
        log(impaired ? `Batting peer impairment: ${moderate ? '18–36' : '65–95'} ms added per direction, 6% application-level random ordinary movement/snapshot drops. TCP remains ordered.` : 'Loopback TCP without artificial delay.');
        const a = peer('A', impaired);
        const host = await connect(a, 'create');
        a.id = host.player;
        const b = peer('B'), c = peer('C'), d = peer('D');
        for (const [index, p] of [b, c, d].entries()) {
            const welcome = await connect(p, 'join', host.room);
            assert.equal(welcome.room, host.room);
            assert.ok(welcome.player > 0);
            p.id = welcome.player;
            await wait(() => a.state?.avatars?.length === index + 2, 'shared roster ' + p.label);
            if (p === b) log('PASS two independent processes see the same room and two seats.');
        }
        const roster = [a, b, c, d];
        await wait(() => roster.every(p => p.state?.avatars?.length === 4), 'four shared rosters');
        if (protocol === 2) assert.equal(avatar(b, a.id).name, 'Player A');
        assert.equal(new Set(roster.map(p => p.child.pid)).size, 4);
        const overflow = peer('overflow');
        assert.match((await connect(overflow, 'join', host.room)).notice, /full/);
        log('PASS four independent processes receive identical roster; fifth connection refused.');
        if (protocol === 2) {
            c.send({ type: 'remove', target: b.id });
            await sleep(180);
            assert.ok(avatar(a, b.id)?.connected);
            log('PASS a non-owner cannot remove another player.');
        }
        const heartbeat = setInterval(() => {
            for (const p of roster) p.send({ type: 'heartbeat' });
        }, 1500);
        try {
            const original = avatar(c, a.id).position;
            a.send({ type: 'move', wave: true, jump: true });
            await wait(() => avatar(c, a.id)?.wave === 1 && avatar(c, a.id)?.position.y > 0.17, 'remote jump and wave');
            a.send({ type: 'move', x: 99, z: -99 });
            await sleep(450);
            assert.ok(Math.abs(avatar(c, a.id).position.z - original.z) < 0.4);
            await move(a, 'x', -0.8);
            await move(a, 'z', 2.7);
            await move(b, 'x', -0.8);
            await move(b, 'z', 4.4);
            await move(a, 'x', 22);
            await move(b, 'x', 22);
            await wait(() => avatar(c, a.id)?.position.x > 21 && avatar(d, b.id)?.position.x > 21, 'spectators see exploration');
            log('PASS emote, jump, invalid movement rejection, and remote movement into the cricket area.');
            const spectatorLog = await attachSpectator(d, roster, host.room);
            a.send({ type: 'challenge', target: b.id, options: { overs: 1, wickets: 1, rules: 1, difficulty: 1 } });
            await wait(() => b.state?.challenger === a.id, 'challenge');
            b.send({ type: 'accept' });
            await wait(() => a.state?.firstReady === -1, 'acceptance');
            a.send({ type: 'ready' }); b.send({ type: 'ready' });
            await wait(() => roster.every(p => p.state?.phase === 1), 'match ready');
            const match = a.state.match;
            assert.ok(roster.every(p => p.state.batter === a.id && p.state.bowler === b.id && p.state.options.rules === 1));
            log('PASS challenge, acceptance, readiness, Classic settings, two participant roles, two spectators.');
            play(c, match, 1, 1);
            await reply(c, 'rejected');
            play(b, match + 1, 1, 1);
            await reply(b, 'rejected');
            play(b, match, 1, 1, { power: 10 });
            await reply(b, 'rejected');
            log('PASS spectator action, wrong match, and invalid power rejected.');

            const started = Date.now();
            play(b, match, 1, 1);
            await reply(b, 'accepted');
            log('Bowling command-to-ack: ' + (Date.now() - started) + ' ms (bowling peer has plain loopback).');
            play(b, match, 1, 1);
            await reply(b, 'rejected');
            await wait(() => a.state?.phase === 3 && a.state.ball.x > 21, 'replicated release');
            play(a, match, 1, 0, {}, a.state.tick - 50);
            await reply(a, 'rejected');
            await wait(() => a.state?.phase === 3 && a.state.tick >= a.state.releaseTick + 52, 'swing window');
            const swingStarted = Date.now();
            play(a, match, 1, 0, {}, a.state.releaseTick + 52);
            await reply(a, 'accepted');
            log('Swing command-to-ack: ' + (Date.now() - swingStarted) + ' ms.');
            play(a, match, 1, 0);
            await reply(a, 'rejected');
            await wait(() => roster.every(p => p.scores.some(m => m.match === match && m.committed.delivery === 1)), 'first score broadcast');
            assert.notEqual(a.scores[0].committed.outcome, 4, 'timed swing avoided the otherwise on-target wicket');
            log('PASS authoritative release and replicated ball, stale/duplicate action rejection, and authoritative batting action.');

            const disconnected = impaired ? a : b;
            const role = c.state.batter === disconnected.id ? 'batter' : 'bowler';
            disconnected.send({ command: 'drop' });
            await wait(() => c.state?.paused, 'paused after player disconnect');
            if (protocol === 2) {
                const unrecognized = await connect(overflow, 'resume', host.room, 'invalid-test-credential');
                assert.match(unrecognized.notice, /unavailable/);
                log('PASS invalid reconnect credentials did not take over the reserved seat.');
            }
            const returning = await connect(disconnected, 'resume', host.room, disconnected.token);
            assert.equal(returning.player, disconnected.id);
            await wait(() => !c.state?.paused && avatar(c, disconnected.id)?.connected, 'role resumed');
            log('PASS match pauses when the ' + role + ' disconnects and resumes under the original seat.');

            let changedInnings = false;
            for (let count = 0; count < 13; count++) {
                await wait(() => b.state?.phase === 1 || b.state?.phase === 5, 'next delivery or finish');
                if (b.state.phase === 5) break;
                const bowler = roster.find(p => p.id === b.state.bowler);
                changedInnings ||= bowler === a;
                play(bowler, match, b.state.delivery + 1, 1);
                await reply(bowler, 'accepted');
                await wait(() => b.state?.phase !== 1, 'delivery began');
            }
            await wait(() => roster.every(p => p.state?.phase === 5), 'all peers see completed match');
            assert.ok(changedInnings);
            const results = roster.map(p => JSON.stringify(p.state.score));
            assert.equal(new Set(results).size, 1);
            const authority = c.scores.filter(m => m.match === match).map(m => m.committed.delivery);
            assert.deepEqual(authority, Array.from({ length: authority.length }, (_, index) => index + 1));
            for (const p of roster.filter(p => p !== disconnected)) {
                assert.deepEqual(p.scores.filter(m => m.match === match).map(m => m.committed.delivery), authority);
            }
            if (spectatorLog) {
                await wait(() => fs.existsSync(spectatorLog) && authority.every(id =>
                    fs.readFileSync(spectatorLog, 'utf8').includes('match=' + match + ' delivery=' + id + ' ')),
                    'visible Unity spectator received each score event');
                log('PASS the rendered Unity spectator received each authoritative score event.');
            }
            log('PASS innings role swap and identical final scores; uninterrupted peers saw exactly one event per delivery: ' + authority.join(',') + '.');
            log('Final scoreboard: ' + results[0]);
            const before = avatar(c, a.id).position;
            a.send({ type: 'move', x: -1 });
            await wait(() => avatar(c, a.id).position.x < before.x - 0.15, 'exploration after match');
            a.send({ type: 'move' });
            a.send({ type: 'rematch', match }); b.send({ type: 'rematch', match });
            await wait(() => roster.every(p => p.state?.match > match), 'rematch');
            play(b, match, 1, 1);
            await reply(b, 'rejected');
            log('PASS exploration after result and mutual rematch.');
            if (spectator) spectator.kill();
            else d.send({ type: 'leave' });
            await wait(() => c.state?.avatars?.length === 3, 'spectator departure', 12000);
            if (!impaired && !spectator) {
                b.send({ command: 'drop' });
                await wait(() => c.state?.paused, 'rematch paused after disconnect');
                await wait(() => c.state?.match === 0 && c.state?.avatars?.length === 2, 'expired seat and cancelled match', 26000);
                log('PASS a missing player times out, freeing the seat and cancelling the rematch.');
            }
            for (const p of [a, b, c]) p.send({ type: 'leave' });
            clearInterval(heartbeat);
            await sleep(400);
            const next = await connect(overflow, 'create');
            assert.ok(next.room && next.room !== host.room);
            if (!impaired && !spectator) {
                const guest = await connect(c, 'join', next.room);
                assert.ok(guest.player > 0);
                overflow.send({ type: 'remove', target: guest.player });
                const rotated = await wait(() => take(overflow, 'welcome'), 'room code rotated after removal');
                assert.notEqual(rotated.room, next.room);
                assert.match((await connect(d, 'join', next.room)).notice, /unavailable/);
                log('PASS owner removes a guest, rotates the code and invalidates the former invitation.');
            }
            overflow.send({ type: 'leave' });
            log('Peer A re-encoded average snapshot bytes including framing: ' + Math.round(a.snapshotBytes / a.snapshots) + '.');
            if (a.rtt.length) log('Peer A server probe RTT range: ' + Math.round(Math.min(...a.rtt)) + '–' + Math.round(Math.max(...a.rtt)) + ' ms.');
            log('PASS spectator departure and room cleanup. Received snapshots: ' + roster.map(p => p.label + '=' + p.snapshots).join(', ') + '.');
        } finally { clearInterval(heartbeat); }
    }
    test().catch(error => { log('FAIL ' + error.stack); process.exitCode = 1; }).finally(() => {
        if (spectator && !spectator.killed) spectator.kill();
        for (const p of children) p.child.kill();
        if (destination) fs.writeFileSync(destination, report.join('\n') + '\n');
    });
}
