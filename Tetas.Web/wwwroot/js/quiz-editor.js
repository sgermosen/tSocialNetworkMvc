(function () {
    'use strict';

    const form = document.querySelector('[data-quiz-editor]');
    const list = form.querySelector('[data-questions]');
    const { toast, fit, isLeaving } = window.Tetas;
    const initial = snapshot();

    function snapshot() {
        return JSON.stringify(Array.from(new FormData(form)).filter(x => x[0] !== '__RequestVerificationToken'));
    }

    function number() {
        list.querySelectorAll('[data-question]').forEach((question, index) => {
            question.querySelector('[data-number]').textContent = index + 1;
            question.querySelectorAll('[data-field]').forEach(field => {
                field.name = `Questions[${index}].${field.dataset.field}`;
            });
            question.querySelectorAll('.option').forEach((option, position) => {
                const correct = option.querySelector('[data-correct]');
                const chosen = correct.checked;
                correct.name = `correcta-${index}`;
                correct.checked = chosen;
                option.querySelector('[data-option]').name = `Questions[${index}].Options[${position}].Text`;
                option.querySelector('[data-flag]').name = `Questions[${index}].Options[${position}].IsCorrect`;
            });
        });
    }

    function mark(question) {
        question.querySelectorAll('.option').forEach(option => {
            option.querySelector('[data-flag]').value = option.querySelector('[data-correct]').checked ? 'true' : 'false';
        });
    }

    form.addEventListener('change', event => {
        if (event.target.matches('[data-correct]')) {
            mark(event.target.closest('[data-question]'));
        }
    });

    form.addEventListener('click', event => {
        if (event.target.closest('[data-add-question]')) {
            const copy = list.lastElementChild.cloneNode(true);
            copy.querySelectorAll('textarea, input:not([type="radio"]):not([data-flag])').forEach(field => { field.value = ''; });
            copy.querySelectorAll('[data-correct]').forEach(field => {
                field.name = 'correcta-nueva';
                field.checked = false;
            });
            copy.querySelectorAll('[data-flag]').forEach(field => { field.value = 'false'; });
            list.append(copy);
            number();
            const text = copy.querySelector('textarea');
            fit(text);
            text.focus();
            copy.scrollIntoView({ behavior: 'smooth', block: 'center' });
        }

        const remove = event.target.closest('[data-remove-question]');
        if (remove) {
            if (list.children.length === 1) {
                toast('El quiz necesita al menos una pregunta.', { bad: true });
                return;
            }
            remove.closest('[data-question]').remove();
            number();
        }
    });

    form.addEventListener('keydown', event => {
        if (event.key === 'Enter' && event.target.matches('[data-option]')) {
            event.preventDefault();
            const options = Array.from(form.querySelectorAll('[data-option]'));
            const next = options[options.indexOf(event.target) + 1];
            if (next) {
                next.focus();
            }
        }
    });

    window.addEventListener('beforeunload', event => {
        if (!isLeaving() && snapshot() !== initial) {
            event.preventDefault();
        }
    });
}());
