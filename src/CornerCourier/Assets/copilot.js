// Finds things on the Copilot page by role and order, not by class name, so restyling doesn't break it.
(() => {
  const visible = e => { const r = e.getBoundingClientRect(); return r.width > 0 && r.height > 0; };
  const clean = s => (s || '').replace(/[\u200b\ufeff]/g, '').replace(/\s+/g, ' ').trim();
  const composer = () => [...document.querySelectorAll('[contenteditable="true"],textarea')].filter(visible).pop();
  const inline = n => {
    if (n.nodeType === 3) return n.textContent;
    if (n.nodeType !== 1 || /^(UL|OL|SCRIPT|STYLE|SVG)$/i.test(n.tagName)) return '';
    const t = [...n.childNodes].map(inline).join('');
    if (!clean(t)) return t;
    if (n.tagName === 'A' && /^https?:/.test(n.href)) return ` [${clean(t).replace(/[\[\]]/g, '')}](${n.href.replace(/\)/g, '%29')}) `;
    if (/^(STRONG|B)$/.test(n.tagName)) return `**${t.trim()}**` + (/\s$/.test(t) ? ' ' : '');
    return n.tagName === 'BR' ? ' ' : t;
  };
  window.__courier = {
    ready: () => !!composer(),
    focus: () => { const c = composer(); if (c) c.focus(); return !!c; },
    typed: () => { const c = composer(); return c ? clean(c.value ?? c.textContent) : ''; },
    answer: prompt => {
      const box = composer(), want = clean(prompt);
      const asked = [...document.querySelectorAll('body *')].filter(e =>
        clean(e.textContent) === want && visible(e) && !(box && box.contains(e)) &&
        !e.closest('nav,aside,header,title,[role="navigation"]')).pop();
      if (!asked) return { busy: true, text: '' };
      const after = (a, b) => !!(a.compareDocumentPosition(b) & Node.DOCUMENT_POSITION_FOLLOWING);
      const out = [];
      for (const e of document.querySelectorAll('h1,h2,h3,h4,h5,h6,p,li,table')) {
        if (!visible(e) || !after(asked, e) || asked.contains(e) || (box && !after(e, box))) continue;
        if (e.closest('nav,aside,[role="navigation"]')) continue;
        if (e.tagName !== 'TABLE' && e.closest('table')) continue;
        if (e.tagName === 'TABLE') {
          [...e.rows].forEach((r, i) => {
            const cells = [...r.cells].map(c => clean(inline(c)).replace(/\|/g, '/'));
            out.push(`| ${cells.join(' | ')} |`);
            if (!i) out.push(`|${cells.map(() => ' --- |').join('')}`);
          });
          continue;
        }
        if (e.tagName !== 'LI' && e.closest('li')) continue;
        const t = clean(inline(e));
        if (!t || /^(copilot|you) said:?$/i.test(t)) continue;
        if (/^H/.test(e.tagName)) out.push('#'.repeat(+e.tagName[1]) + ' ' + t);
        else if (e.tagName === 'LI' && e.parentElement.tagName === 'OL')
          out.push(`${(e.parentElement.start || 1) + [...e.parentElement.children].indexOf(e)}. ${t}`);
        else out.push((e.tagName === 'LI' ? '- ' : '') + t);
      }
      const busy = [...document.querySelectorAll('button')].some(b =>
        visible(b) && /^stop\b/i.test(clean(b.getAttribute('aria-label') || b.textContent)));
      return { busy, text: out.join('\n') };
    }
  };
})();
