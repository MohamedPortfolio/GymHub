// Site-wide behaviour for GymHub.

(function () {
    "use strict";

    // SweetAlert2 confirmation for any form marked with class "delete-form".
    // Optional data attributes: data-confirm-title, data-confirm-text, data-confirm-button.
    document.addEventListener("DOMContentLoaded", function () {
        document.querySelectorAll("form.delete-form").forEach(function (form) {
            if (form.dataset.swalBound === "true") {
                return;
            }
            form.dataset.swalBound = "true";

            form.addEventListener("submit", function (event) {
                if (form.dataset.swalConfirmed === "true") {
                    return; // Already confirmed: let the submit proceed.
                }
                event.preventDefault();

                if (typeof Swal === "undefined") {
                    if (window.confirm(form.dataset.confirmText || "Are you sure?")) {
                        form.dataset.swalConfirmed = "true";
                        form.submit();
                    }
                    return;
                }

                Swal.fire({
                    title: form.dataset.confirmTitle || "Are you sure?",
                    text: form.dataset.confirmText || "You won't be able to recover this item!",
                    icon: "warning",
                    showCancelButton: true,
                    confirmButtonColor: "#e50914",
                    cancelButtonColor: "#6c757d",
                    confirmButtonText: form.dataset.confirmButton || "Yes, delete it!",
                    cancelButtonText: "Cancel",
                    background: "#14171d",
                    color: "#f8f9fa",
                    reverseButtons: true
                }).then(function (result) {
                    if (result.isConfirmed) {
                        form.dataset.swalConfirmed = "true";
                        form.submit();
                    }
                });
            });
        });
    });

    // Small helper used by inline validation scripts (e.g. image preview validation).
    window.gymhubSwal = function (title, text, icon) {
        if (typeof Swal === "undefined") {
            window.alert(text);
            return;
        }
        Swal.fire({
            icon: icon || "warning",
            title: title || "",
            text: text || "",
            confirmButtonColor: "#e50914",
            background: "#14171d",
            color: "#f8f9fa"
        });
    };

    // Auto-update cart product quantities: changing the quantity input saves via AJAX
    // and refreshes the line total and order summary without a page reload or Update button.
    document.addEventListener("DOMContentLoaded", function () {
        var forms = document.querySelectorAll("form.js-cart-qty-form");
        if (!forms.length) {
            return;
        }

        var pendingUpdates = 0;
        var lastUpdateFailed = false;
        var queuedCheckoutForm = null;

        function formatMoney(value) {
            return Number(value).toLocaleString("en-US", {
                minimumFractionDigits: 2,
                maximumFractionDigits: 2
            }) + " EGP";
        }

        forms.forEach(function (form) {
            var input = form.querySelector(".js-cart-qty");
            var spinner = form.querySelector(".js-cart-qty-spinner");
            if (!input) {
                return;
            }

            var inFlight = false;
            var lastValue = input.value;

            function updateQuantity() {
                if (inFlight) {
                    return;
                }

                var quantity = parseInt(input.value, 10);
                var min = parseInt(input.min || "1", 10);
                var max = parseInt(input.max || "0", 10);

                if (isNaN(quantity) || quantity < min) {
                    input.value = lastValue;
                    window.gymhubSwal("Invalid quantity", "Quantity must be at least " + min + ".", "warning");
                    return;
                }

                if (max > 0 && quantity > max) {
                    input.value = lastValue;
                    window.gymhubSwal(
                        "Not enough stock",
                        "Only " + max + " item(s) are available for " + (form.dataset.productName || "this product") + ".",
                        "warning");
                    return;
                }

                if (String(quantity) === String(lastValue)) {
                    input.value = quantity;
                    return;
                }

                if (pendingUpdates === 0) {
                    lastUpdateFailed = false;
                }
                pendingUpdates += 1;
                inFlight = true;
                input.disabled = true;
                if (spinner) {
                    spinner.classList.remove("d-none");
                }

                var body = new FormData(form);
                body.set("quantity", String(quantity));

                fetch(form.action, {
                    method: "POST",
                    body: body,
                    headers: { "X-Requested-With": "XMLHttpRequest" },
                    credentials: "same-origin"
                })
                    .then(function (response) {
                        return response.json()
                            .catch(function () { return { success: false }; })
                            .then(function (data) {
                                if (!response.ok || !data.success) {
                                    throw new Error(data.message || "Could not update the quantity.");
                                }
                                return data;
                            });
                    })
                    .then(function (data) {
                        lastValue = String(data.quantity);
                        input.value = lastValue;
                        if (data.stock != null && Number(data.stock) > 0) {
                            input.max = String(data.stock);
                        }

                        var row = form.closest("[data-cart-product-row]");
                        var lineTotal = row ? row.querySelector("[data-line-total]") : null;
                        if (lineTotal) {
                            lineTotal.textContent = formatMoney(data.lineTotal);
                        }

                        var cartSubtotal = document.querySelector('[data-cart-subtotal="' + data.cartId + '"]');
                        if (cartSubtotal) {
                            cartSubtotal.textContent = Number(data.cartTotal).toLocaleString("en-US", {
                                minimumFractionDigits: 2,
                                maximumFractionDigits: 2
                            });
                        }

                        var productsTotal = document.querySelector("[data-cart-products-total]");
                        if (productsTotal) {
                            productsTotal.textContent = formatMoney(data.productsTotal);
                        }

                        var itemsCount = document.querySelector("[data-cart-items-count]");
                        if (itemsCount) {
                            itemsCount.textContent = String(data.itemsCount);
                        }

                        var grandTotal = document.querySelector("[data-cart-grand-total]");
                        if (grandTotal) {
                            grandTotal.textContent = Number(data.grandTotal).toLocaleString("en-US", {
                                minimumFractionDigits: 2,
                                maximumFractionDigits: 2
                            });
                        }

                        if (typeof toastr !== "undefined") {
                            toastr.options = {
                                progressBar: true,
                                positionClass: "toast-bottom-right",
                                timeOut: "1500"
                            };
                            toastr.success("Cart updated.");
                        }
                    })
                    .catch(function (error) {
                        lastUpdateFailed = true;
                        input.value = lastValue;
                        window.gymhubSwal(
                            "Couldn't update quantity",
                            error && error.message ? error.message : "Please try again.",
                            "warning");
                    })
                    .finally(function () {
                        inFlight = false;
                        input.disabled = false;
                        if (spinner) {
                            spinner.classList.add("d-none");
                        }
                        pendingUpdates = Math.max(0, pendingUpdates - 1);
                        if (pendingUpdates === 0 && queuedCheckoutForm) {
                            var formToSubmit = queuedCheckoutForm;
                            queuedCheckoutForm = null;
                            if (!lastUpdateFailed) {
                                // Submit natively after all cart quantity saves finished.
                                formToSubmit.submit();
                            } else if (typeof toastr !== "undefined") {
                                toastr.error("Your cart changes could not be saved. Please fix the quantity and try again.");
                            }
                        }
                    });
            }

            form.addEventListener("submit", function (event) {
                event.preventDefault();
                updateQuantity();
            });
            input.addEventListener("change", updateQuantity);
        });

        // If the customer changes a quantity and clicks Place Order before the
        // auto-save request finishes, wait for it so the order uses the new quantity.
        document.querySelectorAll("form[action*='/Orders/Checkout']").forEach(function (checkoutForm) {
            checkoutForm.addEventListener("submit", function (event) {
                if (pendingUpdates > 0) {
                    event.preventDefault();
                    queuedCheckoutForm = checkoutForm;
                    if (typeof toastr !== "undefined") {
                        toastr.options = {
                            progressBar: true,
                            positionClass: "toast-bottom-right",
                            timeOut: "1500"
                        };
                        toastr.info("Saving your cart changes...");
                    }
                }
            });
        });
    });

    // Gym details sub-image gallery: prev/next arrows, thumbnail jump and arrow-key support.
    document.addEventListener("DOMContentLoaded", function () {
        var galleries = document.querySelectorAll("[data-gym-gallery]");
        if (!galleries.length) {
            return;
        }

        galleries.forEach(function (gallery) {
            var slides = gallery.querySelectorAll("[data-gallery-slide]");
            var thumbs = gallery.querySelectorAll("[data-gallery-thumb]");
            var prev = gallery.querySelector("[data-gallery-prev]");
            var next = gallery.querySelector("[data-gallery-next]");
            var counter = gallery.querySelector("[data-gallery-current]");
            if (slides.length < 2) {
                return;
            }

            var current = 0;

            function show(index) {
                current = (index + slides.length) % slides.length;
                slides.forEach(function (slide, i) {
                    slide.classList.toggle("d-none", i !== current);
                });
                thumbs.forEach(function (thumb, i) {
                    thumb.classList.toggle("active", i === current);
                });
                if (counter) {
                    counter.textContent = String(current + 1);
                }
            }

            if (prev) {
                prev.addEventListener("click", function () {
                    show(current - 1);
                });
            }

            if (next) {
                next.addEventListener("click", function () {
                    show(current + 1);
                });
            }

            thumbs.forEach(function (thumb) {
                thumb.addEventListener("click", function () {
                    var target = parseInt(thumb.getAttribute("data-gallery-thumb"), 10);
                    if (!isNaN(target)) {
                        show(target);
                    }
                });
            });

            gallery.addEventListener("keydown", function (event) {
                if (event.key === "ArrowLeft") {
                    event.preventDefault();
                    show(current - 1);
                } else if (event.key === "ArrowRight") {
                    event.preventDefault();
                    show(current + 1);
                }
            });
        });
    });
})();
