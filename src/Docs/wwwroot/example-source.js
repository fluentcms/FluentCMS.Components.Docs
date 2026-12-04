class ExampleSourceCopy extends HTMLElement {
    connectedCallback() {
        this.addEventListener('click', this);
    }

    disconnectedCallback() {
        this.removeEventListener('click', this);
    }

    async handleEvent(event) {
        if (!(event.target instanceof Element) || !event.target.closest('button')) return;
        const code = document.getElementById(this.dataset.sourceId);
        const status = this.querySelector('[role="status"]');
        if (!code || !status) return;

        try {
            await navigator.clipboard.writeText(code.textContent);
            status.textContent = 'Copied.';
        } catch {
            const details = code.closest('details');
            if (details) details.open = true;
            const selection = window.getSelection();
            if (selection) {
                const range = document.createRange();
                range.selectNodeContents(code);
                selection.removeAllRanges();
                selection.addRange(range);
            }
            status.textContent = selection ? 'Source selected. Use your browser’s copy command.' : 'Select the Razor to copy it.';
        }
    }
}

customElements.define('docs-source-copy', ExampleSourceCopy);
