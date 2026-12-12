const view = document.querySelector('#game-view');
const soundToggle = document.querySelector('#sound');
const soundLabel = document.querySelector('#sound-label');
const AudioContext = window.AudioContext || window.webkitAudioContext;
const sounds = {
    pick: [392],
    place: [523.25, 659.25],
    remove: [330, 262],
    next: [440, 587.33],
    correct: [523.25, 659.25, 783.99, 1046.50],
    incorrect: [349.23, 261.63],
};

let muted = false;
let audio;
try {
    muted = localStorage.getItem('kotoba-muted') === 'true';
} catch {
    // The toggle still works for this visit if storage is unavailable.
}

async function audioReady() {
    if (muted || !AudioContext) return;
    try {
        audio ??= new AudioContext();
        if (audio.state !== 'running') await audio.resume();
    } catch {
        // Playing a round does not depend on audio output.
    }
}

async function play(cue) {
    await audioReady();
    if (muted || audio?.state !== 'running') return;
    const start = audio.currentTime;
    sounds[cue].forEach((frequency, index) => {
        const time = start + index * 0.075;
        const oscillator = audio.createOscillator();
        const gain = audio.createGain();
        oscillator.type = cue === 'incorrect' ? 'triangle' : 'sine';
        oscillator.frequency.value = frequency;
        gain.gain.setValueAtTime(0.001, time);
        gain.gain.exponentialRampToValueAtTime(0.16, time + 0.018);
        gain.gain.exponentialRampToValueAtTime(0.001, time + 0.22);
        oscillator.connect(gain).connect(audio.destination);
        oscillator.start(time);
        oscillator.stop(time + 0.23);
    });
}

function showSoundPreference() {
    soundToggle.setAttribute('aria-pressed', String(!muted));
    soundLabel.textContent = muted ? 'Âm thanh tắt' : 'Âm thanh bật';
}

if (AudioContext) {
    soundToggle.hidden = false;
    showSoundPreference();
    soundToggle.addEventListener('click', () => {
        muted = !muted;
        showSoundPreference();
        try {
            localStorage.setItem('kotoba-muted', String(muted));
        } catch {
            // The current setting still applies.
        }
        if (!muted) void play('place');
    });
}

function setupRound() {
    const form = view.querySelector('#round-form');
    if (!form || form.dataset.locked === 'true') return;

    const slots = [...form.querySelectorAll('.slot')];
    const tiles = [...form.querySelectorAll('.tile')];
    const inputs = form.querySelector('#selection');
    const check = form.querySelector('#check');
    const clear = form.querySelector('#clear');
    const retry = form.querySelector('#retry');
    const answerArea = form.querySelector('#slots');
    const tileTray = form.querySelector('#tiles');
    const selected = slots.map((_, index) => {
        const input = inputs.children[index];
        return input ? Number(input.value) : null;
    });

    let drag;
    const suppressClick = new WeakSet();

    function render(bump = null) {
        const complete = selected.every(index => index !== null);
        for (const [position, slot] of slots.entries()) {
            const tile = tiles[selected[position]];
            slot.textContent = tile?.dataset.letter ?? '';
            slot.disabled = !tile;
            slot.classList.toggle('filled', Boolean(tile));
            slot.setAttribute('aria-label', tile ? 'Bỏ chữ ' + tile.dataset.letter : 'Ô chữ ' + (position + 1));
            if (position === bump && !window.matchMedia('(prefers-reduced-motion: reduce)').matches) {
                slot.animate([{ transform: 'scale(.88)' }, { transform: 'scale(1.11)' }, { transform: 'scale(1)' }],
                    { duration: 225, easing: 'ease-out' });
            }
        }

        tiles.forEach((tile, index) => { tile.disabled = selected.includes(index); });
        inputs.replaceChildren();
        if (complete) {
            for (const index of selected) {
                const input = document.createElement('input');
                input.type = 'hidden';
                input.name = 'selection[]';
                input.value = index;
                inputs.append(input);
            }
        }
        clear.disabled = selected.every(index => index === null);
        check.disabled = !complete;
        answerArea.classList.remove('shake');
        if (retry) retry.hidden = true;
    }

    function hitRect(element, { clientX: x, clientY: y }) {
        const rect = element.getBoundingClientRect();
        return x >= rect.left && x <= rect.right && y >= rect.top && y <= rect.bottom;
    }

    function dropSlot(event) {
        return slots.findIndex(slot => hitRect(slot, event));
    }

    function dropPosition(event, fromSlot) {
        if (fromSlot !== null) return dropSlot(event);
        return hitRect(answerArea, event) ? selected.indexOf(null) : -1;
    }

    function place(index, position, fromSlot = null) {
        if (position === fromSlot) return;
        const displaced = selected[position];
        selected[position] = index;
        if (fromSlot !== null) selected[fromSlot] = displaced;
        render(position);
        void play('place');
    }

    function remove(position) {
        const index = selected[position];
        selected[position] = null;
        render();
        void play('remove');
        return index;
    }

    function wireDrag(button, getTile, fromSlot = null) {
        button.addEventListener('pointerdown', event => {
            if (drag || !event.isPrimary || event.button !== 0 || button.disabled) return;
            suppressClick.delete(button);
            const index = getTile();
            if (index === null) return;
            drag = {
                pointer: event.pointerId, button, index, fromSlot,
                x: event.clientX, y: event.clientY,
            };
            button.setPointerCapture(event.pointerId);
        });

        button.addEventListener('pointermove', event => {
            if (drag?.button !== button || drag.pointer !== event.pointerId) return;
            if (!drag.ghost && Math.hypot(event.clientX - drag.x, event.clientY - drag.y) < 6) return;

            if (!drag.ghost) {
                const ghost = document.createElement('span');
                ghost.className = 'drag-ghost';
                ghost.setAttribute('aria-hidden', 'true');
                ghost.textContent = tiles[drag.index].dataset.letter;
                const { width, height } = button.getBoundingClientRect();
                ghost.style.width = width + 'px';
                ghost.style.height = height + 'px';
                view.append(ghost);
                drag.ghost = ghost;
                button.classList.add('drag-origin');
                void play('pick');
            }

            const lift = event.pointerType === 'touch' ? 20 : 0;
            drag.ghost.style.left = event.clientX + 'px';
            drag.ghost.style.top = (event.clientY - lift) + 'px';
            const target = dropPosition(event, fromSlot);
            slots.forEach((slot, position) => { slot.classList.toggle('drop-target', position === target); });
            tileTray.classList.toggle('drop-return', fromSlot !== null && hitRect(tileTray, event));
        });

        function finish(event, canDrop) {
            if (drag?.button !== button || drag.pointer !== event.pointerId) return;
            const current = drag;
            drag = null;
            if (!current.ghost) return;

            suppressClick.add(button);
            const target = canDrop ? dropPosition(event, current.fromSlot) : -1;
            current.ghost.remove();
            button.classList.remove('drag-origin');
            slots.forEach(slot => slot.classList.remove('drop-target'));
            tileTray.classList.remove('drop-return');

            if (target !== -1) {
                place(current.index, target, current.fromSlot);
            } else if (canDrop && fromSlot !== null && hitRect(tileTray, event)) {
                remove(fromSlot);
            }
        }

        button.addEventListener('pointerup', event => finish(event, true));
        button.addEventListener('pointercancel', event => finish(event, false));
        button.addEventListener('lostpointercapture', event => finish(event, false));
        button.addEventListener('click', event => {
            if (event.detail > 0 && suppressClick.delete(button)) event.stopImmediatePropagation();
        }, { capture: true });
        button.addEventListener('contextmenu', event => event.preventDefault());
    }

    for (const [index, tile] of tiles.entries()) {
        wireDrag(tile, () => index);
        tile.addEventListener('click', () => {
            const position = selected.indexOf(null);
            if (position === -1) return;
            place(index, position);
            if (!check.disabled) check.focus({ preventScroll: true });
            else tiles.find(option => !option.disabled)?.focus({ preventScroll: true });
        });
    }

    for (const [position, slot] of slots.entries()) {
        wireDrag(slot, () => selected[position], position);
        slot.addEventListener('click', () => {
            tiles[remove(position)]?.focus({ preventScroll: true });
        });
    }

    clear.addEventListener('click', () => {
        selected.fill(null);
        render();
        void play('remove');
        tiles[0]?.focus({ preventScroll: true });
    });
}

setupRound();

let submitting = false;
view.addEventListener('submit', async event => {
    const action = event.submitter?.value;
    if (!action) return;
    event.preventDefault();
    if (submitting) return;

    submitting = true;
    void audioReady();
    const data = new FormData(event.target);
    data.set('action', action);
    view.setAttribute('aria-busy', 'true');
    view.inert = true;

    try {
        const response = await fetch(event.target.action || location.href, {
            method: 'POST',
            body: data,
            cache: 'no-store',
        });
        if (!response.ok) throw new Error('The next game view could not be loaded.');
        const page = new DOMParser().parseFromString(await response.text(), 'text/html');
        const nextView = page.querySelector('#game-view');
        if (!nextView) throw new Error('The game view is missing.');

        view.replaceChildren(...nextView.childNodes);
        view.inert = false;
        setupRound();

        const cue = action === 'check'
            ? (view.querySelector('.success') ? 'correct' : 'incorrect')
            : 'next';
        void play(cue);
        if (action === 'check') {
            const feedback = view.querySelector('.feedback');
            if (feedback) {
                feedback.tabIndex = -1;
                feedback.focus({ preventScroll: true });
            }
        } else {
            const title = view.querySelector('h1');
            title.tabIndex = -1;
            title.focus({ preventScroll: true });
            window.scrollTo(0, 0);
        }
    } catch {
        // Reload the server's current state if a request was interrupted.
        location.reload();
    } finally {
        view.inert = false;
        view.removeAttribute('aria-busy');
        submitting = false;
    }
});
