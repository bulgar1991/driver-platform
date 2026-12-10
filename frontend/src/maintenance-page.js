/*
 * The maintenance page on its own (scripts/maintenance-page.mjs), served by the web server instead
 * of the site while maintenance mode is on (Admin → Website content).
 * - Texts changed in the panel (maintenance.title / maintenance.message) replace the built-in ones.
 * - Once the site is open again, the visitor gets the page they asked for.
 */
;(function () {
  var lang = (document.documentElement.lang || 'en').slice(0, 2)

  fetch('/api/content', { cache: 'no-store' })
    .then(function (r) {
      return r.ok ? r.json() : null
    })
    .then(function (c) {
      var texts = (c && c.texts) || {}
      function apply(key, selector) {
        var value = texts[key] && texts[key][lang]
        var el = document.querySelector(selector)
        if (value && el) el.textContent = value
      }
      apply('maintenance.title', '.maintenance__title')
      apply('maintenance.message', '.maintenance__message')
    })
    .catch(function () {})

  function open() {
    // Opened at /maintenance itself: the home page of this language.
    if (/\/maintenance\/?$/.test(location.pathname)) {
      location.replace(location.pathname.replace(/maintenance\/?$/, ''))
    } else {
      location.reload()
    }
  }

  function check() {
    fetch('/api/site-status', { cache: 'no-store' })
      .then(function (r) {
        return r.ok ? r.json() : null
      })
      .then(function (s) {
        if (s && s.maintenance === false) open()
      })
      .catch(function () {})
  }
  check()
  setInterval(check, 60000)
})()
