// The script of the site, not of the library. It keeps the theme, the density and the direction a reader chose,
// copies text, and filters the Find page where no server reads the query. It is loaded in the head and not
// deferred, so the choices are applied before the page is drawn.
(() => {
  const choices = {
    theme: ['auto', 'light', 'dark'],
    density: ['comfortable', 'compact'],
    dir: ['ltr', 'rtl'],
  };
  const root = document.documentElement;

  const read = (key) => {
    try {
      const value = localStorage.getItem(`site-${key}`);
      return choices[key].includes(value) ? value : choices[key][0];
    } catch {
      return choices[key][0];
    }
  };

  const apply = () => {
    const theme = read('theme');
    if (theme === 'auto') {
      root.removeAttribute('data-fl-theme');
    } else {
      root.setAttribute('data-fl-theme', theme);
    }
    root.setAttribute('data-fl-density', read('density'));
    root.setAttribute('dir', read('dir'));
    for (const button of document.querySelectorAll('[data-site-set]')) {
      const [key, value] = button.dataset.siteSet.split(':');
      button.setAttribute('aria-pressed', read(key) === value ? 'true' : 'false');
    }
    for (const button of document.querySelectorAll('[data-site-cycle]')) {
      button.title = `${button.getAttribute('aria-label').split(':')[0]}: ${read(button.dataset.siteCycle)}`;
    }
  };

  const set = (key, value) => {
    try {
      localStorage.setItem(`site-${key}`, value);
    } catch {
      // A browser that keeps nothing still shows the choice until the next page.
    }
    apply();
  };

  const copied = (button) => {
    if (button.querySelector('svg')) {
      return;
    }
    const text = button.textContent;
    button.textContent = 'Copied';
    setTimeout(() => { button.textContent = text; }, 1500);
  };

  const find = (input) => {
    const words = input.value.toLowerCase().split(' ').filter(Boolean);
    let count = 0;
    for (const item of document.querySelectorAll('[data-site-find-text]')) {
      const shown = words.every((word) => item.dataset.siteFindText.includes(word));
      item.hidden = !shown;
      count += shown ? 1 : 0;
    }
    const status = document.querySelector('[data-site-find-status]');
    if (status) {
      status.textContent = count === 1 ? '1 page' : `${count} pages`;
    }
  };

  const start = () => {
    apply();
    const input = document.querySelector('[data-site-find]');
    const query = new URLSearchParams(location.search).get('q');
    if (input && query && !input.value) {
      input.value = query;
    }
    if (input && root.querySelector('[data-interactive="false"]')) {
      find(input);
    }
  };

  apply();

  document.addEventListener('click', async (event) => {
    const button = event.target.closest('button');
    if (!button) {
      return;
    }
    if (button.dataset.siteSet) {
      set(...button.dataset.siteSet.split(':'));
    } else if (button.dataset.siteCycle) {
      const key = button.dataset.siteCycle;
      const values = choices[key];
      set(key, values[(values.indexOf(read(key)) + 1) % values.length]);
    } else if ('copy' in button.dataset) {
      await navigator.clipboard.writeText(button.closest('.doc-code').querySelector('code').textContent);
      copied(button);
    } else if (button.dataset.copyText) {
      await navigator.clipboard.writeText(button.dataset.copyText);
      copied(button);
    } else if (button.dataset.copyUrl) {
      const response = await fetch(button.dataset.copyUrl);
      await navigator.clipboard.writeText(await response.text());
      copied(button);
    }
  });

  // An example is a part of an application, and its links and forms go to addresses of that application, which the
  // site does not have. They stay on their page, and a note says where they go.
  let note;
  let noteTimer;
  const say = (text) => {
    if (!note?.isConnected) {
      note = document.createElement('div');
      note.className = 'site-note';
      note.setAttribute('role', 'status');
      note.popover = 'manual';
      document.body.append(note);
    }
    note.textContent = text;
    // Shown again, it lies over a dialog that an example opened since.
    note.togglePopover(false);
    note.togglePopover(true);
    clearTimeout(noteTimer);
    noteTimer = setTimeout(() => note.togglePopover(false), 6000);
  };

  const elsewhere = (url) => url.origin === location.origin && url.pathname !== location.pathname;

  // The public site is files, and nothing answers a form that posts. A checkout has a server that does.
  const answered = ['localhost', '127.0.0.1', '[::1]'].includes(location.hostname);

  // Before the router of an interactive page reads the click.
  window.addEventListener('click', (event) => {
    const link = event.target.closest('.doc-example__stage a[href]');
    if (link && elsewhere(new URL(link.href))) {
      event.preventDefault();
      say(`This link belongs to the example. In an application it opens ${link.getAttribute('href')}.`);
    }
  }, true);

  // After an interactive page has taken the form: a form that .NET handles is already prevented.
  window.addEventListener('submit', (event) => {
    const form = event.target;
    if (event.defaultPrevented || !form.closest('.doc-example__stage')) {
      return;
    }
    const action = event.submitter?.getAttribute('formaction') ?? form.getAttribute('action');
    const method = event.submitter?.getAttribute('formmethod') ?? form.getAttribute('method') ?? 'get';
    if (action && elsewhere(new URL(action, document.baseURI))) {
      event.preventDefault();
      say(`This form belongs to the example. In an application it is sent to ${action}.`);
    } else if (method.toLowerCase() === 'post' && !answered) {
      event.preventDefault();
      say('This form posts to the server of an application. The site is files, so nothing answers it here.');
    }
  });

  // Where the page is not interactive, the list of Find follows the box from here.
  document.addEventListener('input', (event) => {
    if (event.target.matches('[data-site-find]') && root.querySelector('[data-interactive="false"]')) {
      find(event.target);
    }
  });

  document.addEventListener('DOMContentLoaded', () => {
    start();
    // A navigation that keeps the document replaces the attributes of <html> with those the server wrote.
    window.Blazor?.addEventListener('enhancedload', start);
  });
})();
