/*
 * Maintenance mode, before the app starts (Admin → Website content → Maintenance mode).
 *
 * The app takes several seconds to start on a first visit and only then could hide the site; until
 * then visitors would see the booking form of a closed site. This small script is loaded from the
 * page's <head> (async, served from the site root so it is never cached stale): it asks the API at
 * once and, when the site is closed for this visitor, hides the site the moment the answer comes
 * (html.site-closed) and covers the page with the same "back soon" card the app shows
 * (MaintenanceComponent, styles in styles/_maintenance.scss). The app reuses the answer (window.__siteStatus) and removes the cover
 * when it takes over. Signed-in staff and personal links (a client's booking, a review, a driver's
 * shifts) are never covered.
 *
 * Built-in texts: the same as features/maintenance/maintenance-texts.ts and its translations; texts
 * changed in the panel (maintenance.title / maintenance.message) win.
 */
;(function () {
  if (typeof window === 'undefined' || typeof fetch !== 'function') return
  var TEXTS = {
    en: {
      eyebrow: 'Maintenance',
      title: "We'll be back soon",
      message:
        'We are updating our website. Online booking opens again shortly. For a ride in the meantime, contact us directly.',
    },
    it: {
      eyebrow: 'Manutenzione',
      title: 'Torniamo presto',
      message:
        'Stiamo aggiornando il nostro sito. La prenotazione online riapre a breve. Per una corsa nel frattempo, ci contatti direttamente.',
    },
    de: {
      eyebrow: 'Wartung',
      title: 'Wir sind bald zurück',
      message:
        'Wir aktualisieren gerade unsere Website. Die Online-Buchung ist in Kürze wieder möglich. Für eine Fahrt in der Zwischenzeit kontaktieren Sie uns bitte direkt.',
    },
    fr: {
      eyebrow: 'Maintenance',
      title: 'Nous revenons bientôt',
      message:
        'Nous mettons à jour notre site. La réservation en ligne rouvre très bientôt. Pour un trajet en attendant, contactez-nous directement.',
    },
  }
  /** Pages that stay open (same as `openInMaintenance` in app.routes.ts), and the panel. */
  var OPEN = /^(login|admin|driver\/|my-booking\/|review\/|dev\/)/

  var status = fetch('/api/site-status', { cache: 'no-store' })
    .then(function (r) {
      return r.ok ? r.json() : null
    })
    .catch(function () {
      return null
    })
  window.__siteStatus = status

  function signedIn() {
    try {
      var token = localStorage.getItem('md.access_token')
      var expires = localStorage.getItem('md.access_token_expires')
      return !!token && !!expires && Date.parse(expires) > Date.now()
    } catch (e) {
      return false
    }
  }

  function path() {
    var base = (document.querySelector('base') || {}).getAttribute
      ? document.querySelector('base').getAttribute('href') || '/'
      : '/'
    var p = location.pathname
    if (p.indexOf(base) === 0) p = p.slice(base.length)
    return p.replace(/^\/+/, '')
  }

  if (signedIn() || OPEN.test(path())) return

  status.then(function (s) {
    if (!s || !s.maintenance) return
    // Hidden at once, even while the page is still loading; the card once the page is there.
    document.documentElement.classList.add('site-closed')
    // Not on DOMContentLoaded: that waits for the app's own scripts. As soon as the header's logo
    // has arrived (or the page is complete), draw the card.
    ;(function whenReady() {
      if (
        document.body &&
        (document.querySelector('app-logo') ||
          document.readyState !== 'loading')
      ) {
        cover()
      } else {
        setTimeout(whenReady, 30)
      }
    })()
  })

  function cover() {
    // The app may already have taken over (it then shows its own card or the site).
    if (!document.documentElement.classList.contains('site-closed')) return
    if (document.querySelector('app-maintenance')) return
    var lang = (document.documentElement.lang || 'en').slice(0, 2)
    var t = TEXTS[lang] || TEXTS.en
    var cover = document.createElement('main')
    cover.id = 'maintenance-cover'
    cover.className = 'maintenance'
    var card = document.createElement('div')
    card.className = 'maintenance__card'
    cover.appendChild(card)
    // The logo as the page already drew it (header), at the large size.
    var logo = document.querySelector('app-site-header app-logo, app-logo')
    if (logo) {
      var copy = logo.cloneNode(true)
      var inner = copy.querySelector('.logo')
      if (inner) inner.classList.add('logo--lg')
      card.appendChild(copy)
    }
    function add(tag, className, text) {
      var el = document.createElement(tag)
      el.className = className
      if (text) el.textContent = text
      card.appendChild(el)
      return el
    }
    add('span', 'maintenance__line').setAttribute('aria-hidden', 'true')
    add('p', 'eyebrow', t.eyebrow)
    var title = add('h1', 'maintenance__title', t.title)
    var message = add('p', 'maintenance__message', t.message)
    document.body.appendChild(cover)
    // Texts changed in Admin → Website content.
    fetch('/api/content')
      .then(function (r) {
        return r.ok ? r.json() : null
      })
      .then(function (c) {
        var texts = (c && c.texts) || {}
        var tt = texts['maintenance.title'] && texts['maintenance.title'][lang]
        var mm =
          texts['maintenance.message'] && texts['maintenance.message'][lang]
        if (tt) title.textContent = tt
        if (mm) message.textContent = mm
      })
      .catch(function () {})
  }
})()
