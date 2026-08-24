// Handles quantity changes and Add to Cart / Buy Now actions for Book details page
(function () {
    function getQuantity() {
        var el = document.getElementById('quantity');
        if (!el) return 1;
        var v = parseInt(el.value, 10);
        if (isNaN(v) || v < 1) v = 1;
        return v;
    }

    window.increaseQuantity = function () {
        var el = document.getElementById('quantity');
        var v = getQuantity();
        el.value = v + 1;
    };

    window.decreaseQuantity = function () {
        var el = document.getElementById('quantity');
        var v = getQuantity();
        if (v > 1) el.value = v - 1;
    };

    // helper to POST JSON
    function postJson(url, data) {
        return fetch(url, {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                'RequestVerificationToken': getAntiForgeryToken()
            },
            body: JSON.stringify(data)
        }).then(function (r) { return r.json(); });
    }

    function getAntiForgeryToken() {
        var el = document.querySelector('input[name="__RequestVerificationToken"]');
        return el ? el.value : '';
    }

    // wire buttons (delegated) when DOM ready
    document.addEventListener('DOMContentLoaded', function () {
        document.body.addEventListener('click', function (e) {
            var t = e.target;
            if (!t) return;

            if (t.matches('.add-to-cart')) {
                e.preventDefault();
                var bookId = parseInt(t.getAttribute('data-book-id'), 10);
                postJson('/Cart/AddToCart', { bookId: bookId, amount: getQuantity() })
                    .then(function (res) {
                        if (res.success) {
                            alert('Added to cart');
                        } else {
                            alert(res.message || 'Failed to add to cart');
                        }
                    });
            }

            if (t.matches('.buy-now')) {
                e.preventDefault();
                var bookId = parseInt(t.getAttribute('data-book-id'), 10);
                postJson('/Cart/BuyNow', { bookId: bookId, amount: getQuantity() })
                    .then(function (res) {
                        if (res.success && res.redirectUrl) {
                            window.location = res.redirectUrl;
                        } else if (res.message) {
                            alert(res.message);
                        }
                    });
            }
        }, false);
    });
})();
