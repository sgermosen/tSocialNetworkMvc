(function () {
    'use strict';

    const { h, icon, toast, live } = window.Tetas;
    const connection = live.connection;
    const quizId = Number(document.body.dataset.quiz);
    const me = document.body.dataset.user;
    const stage = document.querySelector('[data-stage]');
    const controls = document.querySelector('[data-controls]');
    const count = document.querySelector('[data-count]');
    const letters = ['a', 'b', 'c', 'd'];
    let state = null;
    let endsAt = 0;
    let ticking = null;

    function avatar(person) {
        const box = h('span', { class: 'avatar sm', 'data-tone': person.tone, 'aria-hidden': 'true' });
        box.append(person.pictureUrl ? h('img', { src: person.pictureUrl, alt: '' }) : person.initials);
        return box;
    }

    function points(value) {
        return `${value.toLocaleString('es')} ${value === 1 ? 'punto' : 'puntos'}`;
    }

    function call(method, ...args) {
        return connection.invoke(method, quizId, ...args).catch(() => {
            toast('No hay conexión. Inténtalo otra vez.', { bad: true });
            return null;
        });
    }

    function setControls(...buttons) {
        controls.replaceChildren(...buttons);
        controls.hidden = buttons.length === 0;
    }

    function hostButton(text, method, css) {
        return h('button', {
            class: css || 'button yellow big', type: 'button', onclick: event => {
                event.currentTarget.setAttribute('aria-busy', 'true');
                call(method);
            }
        }, text);
    }

    function stopClock() {
        cancelAnimationFrame(ticking);
        ticking = null;
    }

    function clock() {
        const bar = h('span');
        const box = h('div', { class: 'clock', role: 'timer', 'aria-label': `${state.seconds} segundos` }, bar);
        const total = state.seconds * 1000;
        function tick() {
            const left = Math.max(0, endsAt - performance.now());
            bar.style.transform = `scaleX(${left / total})`;
            box.classList.toggle('hurry', left < 5000);
            if (left > 0) {
                ticking = requestAnimationFrame(tick);
            }
        }
        stopClock();
        ticking = requestAnimationFrame(tick);
        return box;
    }

    function options(active) {
        const question = state.question;
        const revealed = state.phase === 'reveal';
        return h('div', { class: 'answers' }, question.options.map((option, index) => {
            const css = ['answer', letters[index % letters.length]];
            if (state.myOptionId === option.id) {
                css.push('chosen');
            }
            if (revealed) {
                css.push(option.id === question.correctId ? 'correct' : 'faded');
            }
            return h('button', {
                class: css.join(' '), type: 'button', disabled: !active && !revealed && !state.isHost, 'data-option': option.id,
                onclick: active ? () => answer(option.id) : null
            }, h('span', { class: 'shape' }), h('span', null, option.text),
                revealed ? h('span', { class: 'tally' }, String(option.count)) : null);
        }));
    }

    async function answer(optionId) {
        if (state.myOptionId) {
            return;
        }
        state.myOptionId = optionId;
        paint();
        const accepted = await call('AnswerQuiz', state.question.id, optionId);
        if (accepted === false && state.phase === 'question') {
            state.myOptionId = null;
            paint();
            toast('No llegó a tiempo.', { bad: true });
        } else if (accepted === null) {
            state.myOptionId = null;
            paint();
        }
    }

    function ranking() {
        return h('ol', { class: 'ranking' }, state.players.map(player =>
            h('li', { class: player.person.id === me ? 'me' : null },
                h('span', { class: 'place' }, String(player.position)), avatar(player.person),
                h('span', { class: 'grow' }, player.person.name), h('span', null, points(player.points)))));
    }

    function lobby() {
        const names = h('ul', { class: 'players' }, state.players.map(player => h('li', null, avatar(player.person), player.person.name)));
        if (state.isHost) {
            setControls(hostButton('Empezar', 'NextQuiz'), hostButton('Cancelar', 'CloseQuiz', 'button outline big'));
            controls.firstElementChild.disabled = state.players.length === 0;
            return [
                h('h1', null, state.players.length === 0 ? 'Esperando a la clase' : `Ya están ${state.players.length}`),
                h('p', null, 'Diles que abran la aplicación y toquen «Quiz en vivo». Empieza cuando estén todos.'),
                names
            ];
        }
        setControls();
        return [h('h1', null, '¡Ya estás dentro!'), h('p', null, 'Empieza cuando tu docente lo decida. Mientras más rápido aciertes, más puntos.'), names];
    }

    function question() {
        const answered = state.myOptionId;
        setControls(...(state.isHost ? [hostButton('Mostrar la respuesta', 'RevealQuiz', 'button outline big')] : []));
        return [
            clock(),
            h('p', { 'data-answered': true }, state.isHost ? progress() : answered ? 'Respuesta enviada. Esperando a los demás…' : `Pregunta ${state.number} de ${state.total}`),
            h('h1', null, state.question.text),
            options(!state.isHost && !answered)
        ];
    }

    function progress() {
        return `Pregunta ${state.number} de ${state.total} · respondieron ${state.answeredCount} de ${state.playerCount}`;
    }

    function reveal() {
        const lastOne = state.number === state.total;
        setControls(...(state.isHost ? [hostButton(lastOne ? 'Ver resultados' : 'Siguiente pregunta', 'NextQuiz')] : []));
        const explanation = state.question.explanation ? h('p', { class: 'explain' }, state.question.explanation) : null;
        if (state.isHost) {
            return [h('h1', null, state.question.text), options(false), explanation, ranking()];
        }
        const good = state.myLastPoints > 0;
        const text = good ? '¡Correcto!' : state.myOptionId ? 'Esta vez no' : 'Se acabó el tiempo';
        return [
            h('div', { class: good ? 'verdict good' : 'verdict bad' }, icon(good ? 'circle-check' : state.myOptionId ? 'circle-x' : 'timer'),
                h('h1', null, text), h('p', null, good ? `+${points(state.myLastPoints)}` : 'Fíjate en la respuesta correcta.')),
            state.me ? h('p', null, `Vas en el puesto ${state.me.position} con ${points(state.me.points)}.`) : null,
            options(false),
            explanation
        ];
    }

    function finished() {
        stopClock();
        const back = h('a', { class: 'button yellow big', href: document.body.dataset.back }, state.isHost ? 'Ver el informe' : 'Ver mis respuestas');
        setControls(back);
        if (state.isHost) {
            call('CloseQuiz');
        }
        if (state.players.length === 0) {
            return [h('h1', null, 'El quiz terminó'), h('p', null, 'Nadie llegó a jugar.')];
        }
        return [
            h('h1', null, state.me ? `Quedaste en el puesto ${state.me.position}` : 'Resultados'),
            state.me ? h('p', null, `Acertaste ${state.me.correct} de ${state.total}.`) : null,
            ranking()
        ];
    }

    function paint() {
        stopClock();
        const views = { lobby, question, reveal, finished };
        stage.replaceChildren(...views[state.phase]().filter(Boolean));
        count.replaceChildren(icon('users-round'), ` ${state.playerCount}`);
    }

    function receive(next) {
        if (!next) {
            location.href = document.body.dataset.back;
            return;
        }
        if (state && state.phase === 'finished' && next.phase === 'finished') {
            return;
        }
        state = next;
        endsAt = performance.now() + state.remainingMs;
        paint();
    }

    connection.on('quiz', next => {
        if (next.quizId === quizId) {
            receive(next);
        }
    });

    connection.on('quizProgress', data => {
        if (state && data.quizId === quizId && state.phase === 'question') {
            state.answeredCount = data.answered;
            state.playerCount = data.players;
            if (state.isHost) {
                stage.querySelector('[data-answered]').textContent = progress();
            }
        }
    });

    live.whenReady(async () => receive(await call('JoinQuiz')));

    document.addEventListener('keydown', event => {
        const index = letters.indexOf(event.key.toLowerCase());
        if (state && state.phase === 'question' && !state.isHost && !state.myOptionId && index >= 0 && state.question.options[index]) {
            answer(state.question.options[index].id);
        }
    });

    if ('wakeLock' in navigator) {
        const keepOn = () => navigator.wakeLock.request('screen').catch(() => null);
        keepOn();
        document.addEventListener('visibilitychange', () => {
            if (!document.hidden) {
                keepOn();
            }
        });
    }
}());
