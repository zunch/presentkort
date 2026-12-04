// Reloads a page that waits for something to happen elsewhere, such as a message from the payment provider. The page
// marks itself with data-reload-after (milliseconds). The timer is set again after every enhanced navigation, so it
// only ever reloads the page that asked for it.
(() => {
    let timer;
    function schedule() {
        clearTimeout(timer);
        const element = document.querySelector("[data-reload-after]");
        if (element) {
            timer = setTimeout(() => location.reload(), Number(element.dataset.reloadAfter));
        }
    }
    schedule();
    Blazor.addEventListener("enhancedload", schedule);
})();
