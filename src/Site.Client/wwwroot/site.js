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
  const note = document.createElement('div');
  note.className = 'site-note';
  note.setAttribute('role', 'status');
  note.dir = 'ltr';
  note.popover = 'manual';
  let noteTimers = [];

  const hush = () => {
    noteTimers.forEach(clearTimeout);
    note.remove();
  };

  // What is outside an open modal dialog is not read to anyone, so the note goes inside it.
  const place = () => {
    ([...document.querySelectorAll('dialog:modal')].at(-1) ?? document.body).append(note);
    note.showPopover();
  };

  // A live region is read when its text changes after it is in the page, so the text follows the note.
  const say = (text) => {
    hush();
    note.textContent = '';
    place();
    noteTimers = [setTimeout(() => { note.textContent = text; }, 100), setTimeout(hush, 6000)];
  };

  // The dialog may close by the same press, and the note stays.
  document.addEventListener('close', (event) => {
    if (event.target.contains(note)) {
      place();
    }
  }, true);

  const elsewhere = (address) => {
    if (!URL.canParse(address, document.baseURI)) {
      return false;
    }
    const url = new URL(address, document.baseURI);
    return url.origin === location.origin && url.pathname !== location.pathname;
  };

  // Before the router of an interactive page reads the click. .NET may handle the click itself, as the heading of a
  // table that sorts does, and then prevents it too: that link did its work, and there is nothing to say.
  const hold = (event) => {
    if (event.button === 2) {
      return;
    }
    hush();
    const address = event.target.closest?.('.doc-example__stage a[href]')?.getAttribute('href');
    if (address === undefined || !elsewhere(address)) {
      return;
    }
    let handled = false;
    event.preventDefault();
    event.preventDefault = () => { handled = true; };
    setTimeout(() => {
      if (!handled) {
        say(`This link belongs to the example. In an application it opens ${address}.`);
      }
    });
  };
  window.addEventListener('click', hold, true);
  window.addEventListener('auxclick', hold, true);

  // After an interactive page has taken the form: a form that .NET handles is already prevented.
  window.addEventListener('submit', (event) => {
    const form = event.target;
    if (event.defaultPrevented || !form.closest('.doc-example__stage')) {
      return;
    }
    const action = event.submitter?.getAttribute('formaction') ?? form.getAttribute('action');
    const method = event.submitter?.getAttribute('formmethod') ?? form.getAttribute('method') ?? 'get';
    if (action && elsewhere(action)) {
      event.preventDefault();
      say(`This form belongs to the example. In an application it is sent to ${action}.`);
    } else if (method.toLowerCase() === 'post' && 'siteFiles' in root.dataset) {
      event.preventDefault();
      say('This form posts to the server of an application. This page is a file, so nothing answers it here.');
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
