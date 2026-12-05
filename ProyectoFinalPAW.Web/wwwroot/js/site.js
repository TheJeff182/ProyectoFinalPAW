// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.

// Se implementa la lectura en voz alta con la voz del navegador (speechSynthesis).
(() => {
    // Los botones son ocultados si el navegador no soporta la lectura.
    if (!('speechSynthesis' in window)) {
        document.querySelectorAll('.js-tts-play, .js-tts-stop').forEach(b => b.classList.add('d-none'));
        return;
    }

    let activeCard = null;

    // Se muestra el botón de leer o el de detener según el estado de la tarjeta.
    const setReading = (card, reading) => {
        if (!card) return;
        card.querySelector('.js-tts-play')?.classList.toggle('d-none', reading);
        card.querySelector('.js-tts-stop')?.classList.toggle('d-none', !reading);
    };

    // La lectura actual es detenida y la tarjeta vuelve a su estado inicial.
    const stop = () => {
        window.speechSynthesis.cancel();
        setReading(activeCard, false);
        activeCard = null;
    };

    // Los clics de los botones son capturados en todo el documento.
    document.addEventListener('click', e => {
        const play = e.target.closest('.js-tts-play');
        const stopBtn = e.target.closest('.js-tts-stop');

        if (stopBtn) {
            stop();
            return;
        }
        if (!play) return;

        // Se detiene cualquier lectura anterior antes de empezar una nueva.
        stop();

        const text = (play.dataset.ttsText || '').trim();
        if (!text) return;

        // El texto es leído en inglés y la tarjeta se marca como activa.
        const utterance = new SpeechSynthesisUtterance(text);
        utterance.lang = 'en-US';
        activeCard = play.closest('.card');
        utterance.onend = () => {
            if (activeCard === play.closest('.card')) stop();
        };

        setReading(activeCard, true);
        window.speechSynthesis.speak(utterance);
    });
})();
