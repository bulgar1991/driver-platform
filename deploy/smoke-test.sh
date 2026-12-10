#!/bin/sh
# Read-only checks after a deployment: nothing is booked or paid.
#   ./smoke-test.sh https://helvetic-vip-transfer.com   (English at the root, the default)
#   ./smoke-test.sh https://magnusdrive.it it           (a server with SITE_LANGUAGE=it)
set -eu
# Site pages are checked as the panel's browser sees them (md_staff cookie), so they are the real
# site even while maintenance mode is on; what visitors get is checked at the end.
staff="md_staff=1"
base="${1:?usage: smoke-test.sh <https://site> [main language, default en]}"
main="${2:-en}"
fail=0

check() {
    name="$1"; url="$2"; expect="$3"
    code=$(curl -s -b "$staff" -o /tmp/smoke.$$ -w '%{http_code}' "$url")
    if [ "$code" = "$expect" ]; then echo "ok    $name ($code)"; else echo "FAIL  $name: $code, expected $expect"; fail=1; fi
}

check "site"              "$base/"                                   200
check "spa route"         "$base/book"                               200
check "api health"        "$base/api/health"                         200
check "booking options"   "$base/api/booking-options"                200
check "partner docs"      "$base/api/partner/openapi/partner.json"   200
check "admin needs login" "$base/api/admin/bookings"                 401
check "partner needs key" "$base/api/partner/v1/bookings"            401
check "no dev payments"   "$base/api/dev/payments/x"                 404

check "sitemap"           "$base/sitemap.xml"                        200

# SEO: pages prerendered for this domain, private pages kept out of search results.
seo() {
    name="$1"; ok="$2"
    if [ "$ok" = yes ]; then echo "ok    $name"; else echo "FAIL  $name"; fail=1; fi
}
curl -s -b "$staff" "$base/tariffs" | grep -q "<link rel=\"canonical\" href=\"$base/tariffs\">" && r=yes || r=no
seo "tariffs prerendered with canonical $base/tariffs" "$r"
curl -s -b "$staff" "$base/robots.txt" | grep -q "^Sitemap: $base/sitemap.xml" && r=yes || r=no
seo "robots.txt points to the sitemap" "$r"
curl -sI -b "$staff" "$base/admin" | grep -qi "^x-robots-tag: noindex" && r=yes || r=no
seo "panel marked noindex" "$r"
for lang in it en de fr; do
    [ "$lang" = "$main" ] && continue
    curl -s -b "$staff" "$base/$lang/" | grep -q "<html lang=\"$lang\"" && r=yes || r=no
    seo "/$lang/ served in $lang" "$r"
done
curl -s -b "$staff" "$base/" | grep -q "<html lang=\"$main\"" && r=yes || r=no
seo "/ served in the main language ($main)" "$r"

headers=$(curl -sI -b "$staff" "$base/")
for h in strict-transport-security content-security-policy x-content-type-options; do
    if echo "$headers" | grep -qi "^$h:"; then echo "ok    header $h"; else echo "FAIL  header $h missing"; fail=1; fi
done
# What visitors get: the site, or in maintenance mode (Admin → Website content) the separate
# "back soon" page (503, noindex) while personal links stay open.
visitor() {
    curl -s -o /tmp/smoke.$$ -D /tmp/smoke-h.$$ -w '%{http_code}' "$1"
}
other=it; [ "$main" = it ] && other=en
if curl -s "$base/api/site-status" | grep -q '"maintenance":true'; then
    echo "info  maintenance mode is ON"
    for page in "/" "/$other/tariffs"; do
        code=$(visitor "$base$page")
        if [ "$code" = 503 ] && grep -q 'class="maintenance' /tmp/smoke.$$ && ! grep -q 'app-site-header' /tmp/smoke.$$ \
            && grep -qi '^x-robots-tag: noindex' /tmp/smoke-h.$$; then
            echo "ok    visitor gets the maintenance page at $page (503)"
        else
            echo "FAIL  visitor at $page: $code, expected the maintenance page (503)"; fail=1
        fi
    done
    code=$(visitor "$base/my-booking/X/y")
    if [ "$code" = 200 ] && ! grep -q 'class="maintenance' /tmp/smoke.$$; then echo "ok    booking links stay open (200)"
    else echo "FAIL  booking link: $code, expected the site (200)"; fail=1; fi
else
    echo "info  maintenance mode is off"
    code=$(visitor "$base/")
    if [ "$code" = 200 ] && ! grep -q 'class="maintenance' /tmp/smoke.$$; then echo "ok    visitor gets the site (200)"
    else echo "FAIL  visitor at /: $code, expected the site (200)"; fail=1; fi
fi
rm -f /tmp/smoke.$$ /tmp/smoke-h.$$
exit $fail
