(function () {
    'use strict';

    const { send, toast } = window.Tetas;
    const root = document.querySelector('[data-attempt]');
    const saved = document.querySelector('[data-saved]');
    const progress = document.querySelector('[data-progress]');
    const pending = new Set();

    function paint() {
        progress.value = root.querySelectorAll('input[type="radio"]:checked').length;
    }

    async function save(form) {
        saved.textContent = 'Guardando…';
        pending.add(form);
        try {
            await send(form.getAttribute('action'), { method: 'POST', body: new FormData(form) });
            pending.delete(form);
            saved.textContent = pending.size ? 'Guardando…' : 'Guardado';
        } catch (error) {
            saved.textContent = 'Sin guardar';
            toast(error.message, { bad: true });
        }
    }

    root.addEventListener('change', event => {
        const form = event.target.closest('[data-answer]');
        paint();
        save(form);
    });

    root.addEventListener('submit', event => event.preventDefault());

    document.querySelector('[data-finish]').addEventListener('submit', async event => {
        const form = event.target;
        if (form.dataset.ready === 'true') {
            return;
        }

        event.preventDefault();
        event.stopPropagation();
        await Promise.all(Array.from(pending).map(save));
        await new Promise(resolve => setTimeout(resolve));
        if (pending.size) {
            return;
        }

        const missing = Number(progress.max) - Number(progress.value);
        if (missing) {
            form.dataset.confirm = missing === 1 ? 'Te falta 1 pregunta' : `Te faltan ${missing} preguntas`;
            form.dataset.detail = 'Si entregas ahora, las que faltan cuentan como incorrectas.';
            form.dataset.yes = 'Entregar así';
        } else {
            delete form.dataset.confirm;
        }
        form.dataset.ready = 'true';
        form.requestSubmit();
        delete form.dataset.ready;
    });
}());
