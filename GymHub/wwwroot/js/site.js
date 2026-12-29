// Site-wide behaviour for GymHub.

(function () {
    "use strict";

    // Read current design tokens so dialogs follow the active dark/light theme.
    function swalTheme() {
        var styles = window.getComputedStyle(document.documentElement);
        var surface = styles.getPropertyValue("--gh-surface").trim();
        var text = styles.getPropertyValue("--gh-text").trim();
        return {
            background: surface || "#14171d",
            color: text || "#f8f9fa"
        };
    }

    // Clean fallback for missing/broken images marked with data-img-fallback.
    // Capture phase is required because image error events do not bubble.
    document.addEventListener("error", function (event) {
        var img = event.target;
        if (!img || img.tagName !== "IMG") {
            return;
        }
        var fallback = img.getAttribute("data-img-fallback");
        if (!fallback || img.dataset.imgFallbackApplied === "true") {
            return;
        }
        img.dataset.imgFallbackApplied = "true";
        img.src = fallback;
    }, true);

    // ------------------------------------------------------------------
    // Homepage: custom dropdowns, dependent Area filter and live results
    // ------------------------------------------------------------------
    // - Every filter change refreshes only the results region (no page reload)
    //   and updates the URL, so refreshing or sharing the page keeps the filters.
    // - With JavaScript disabled, the native selects + GET form work as before.
    document.addEventListener("DOMContentLoaded", function () {
        var form = document.getElementById("search");
        var results = document.getElementById("gymsResults");
        var gymsSection = document.getElementById("gyms");
        if (!form || !results || !gymsSection) {
            return;
        }

        var mapElement = document.getElementById("areaMap");
        var govSelect = form.querySelector("[data-governorate-select]");
        var areaSelect = form.querySelector("[data-area-select]");
        var nameInput = form.querySelector('input[name="GymName"]');
        var sortSelect = form.querySelector('select[name="Sort"]');
        var ratingInputs = Array.prototype.slice.call(form.querySelectorAll('input[name="MinRating"]'));
        var resetLink = form.querySelector(".gh-search-reset");
        var prefersReducedMotion = !!(window.matchMedia && window.matchMedia("(prefers-reduced-motion: reduce)").matches);
        var countFrame = null;
        var displayedCount = 0;

        var areasByGovernorate = {};
        if (mapElement && govSelect && areaSelect) {
            try {
                areasByGovernorate = JSON.parse(mapElement.textContent || "{}") || {};
            } catch (error) {
                areasByGovernorate = {};
            }
        }
        var areaCascadeReady = !!(govSelect && areaSelect);
        var allAreaLabel = areaSelect ? (areaSelect.dataset.allLabel || "All areas") : "All areas";

        // ---- Custom rounded dropdowns built on top of the native selects ----
        var combos = [];

        function closeAllCombos(except) {
            combos.forEach(function (combo) {
                if (combo !== except && combo._closeCombo) {
                    combo._closeCombo();
                }
            });
        }

        function enhanceSelect(select) {
            var wrap = select.closest("[data-combo]");
            if (!wrap) {
                return null;
            }
            wrap.classList.add("gh-combo", "gh-combo-ready");

            var isSmall = select.classList.contains("gh-sort-select");
            var button = document.createElement("button");
            button.type = "button";
            button.id = select.id + "Trigger";
            button.className = "gh-combo-btn" + (isSmall ? " gh-combo-btn-sm" : "");
            button.setAttribute("aria-haspopup", "listbox");
            button.setAttribute("aria-expanded", "false");

            var valueSpan = document.createElement("span");
            valueSpan.id = select.id + "Value";
            valueSpan.className = "gh-combo-value";
            button.appendChild(valueSpan);

            // Keep the visible field label attached to the new trigger, and name the trigger
            // with both the label and the current value.
            var label = form.querySelector('label[for="' + select.id + '"]');
            if (label) {
                label.id = label.id || (select.id + "Label");
                label.htmlFor = button.id;
                button.setAttribute("aria-labelledby", label.id + " " + valueSpan.id);
            }
            select.tabIndex = -1;
            select.setAttribute("aria-hidden", "true");
            var caret = document.createElement("i");
            caret.className = "bi bi-chevron-down";
            caret.setAttribute("aria-hidden", "true");
            button.appendChild(caret);

            var list = document.createElement("ul");
            list.id = select.id + "List";
            list.className = "gh-combo-list" + (isSmall ? " gh-combo-list-sm" : "");
            list.setAttribute("role", "listbox");
            list.hidden = true;
            button.setAttribute("aria-controls", list.id);

            wrap.appendChild(button);
            wrap.appendChild(list);

            var items = [];
            var activeIndex = 0;

            function setActive(index) {
                if (!items.length) {
                    return;
                }
                activeIndex = Math.max(0, Math.min(items.length - 1, index));
                items.forEach(function (item, i) {
                    item.classList.toggle("is-active", i === activeIndex);
                });
                // Scroll only inside the popup so the page itself never jumps while navigating options.
                var item = items[activeIndex];
                var itemTop = item.offsetTop;
                var itemBottom = itemTop + item.offsetHeight;
                if (itemTop < list.scrollTop) {
                    list.scrollTop = itemTop;
                } else if (itemBottom > list.scrollTop + list.clientHeight) {
                    list.scrollTop = itemBottom - list.clientHeight;
                }
            }

            function sync() {
                var index = Math.max(0, select.selectedIndex);
                items.forEach(function (item, i) {
                    item.setAttribute("aria-selected", i === index ? "true" : "false");
                });
                valueSpan.textContent = select.options[index] ? select.options[index].textContent : "";
                button.disabled = select.disabled;
            }

            function build() {
                list.innerHTML = "";
                items = Array.prototype.map.call(select.options, function (option, index) {
                    var item = document.createElement("li");
                    item.id = list.id + "Opt" + index;
                    item.className = "gh-combo-option";
                    item.setAttribute("role", "option");
                    item.dataset.value = option.value;
                    var text = document.createElement("span");
                    text.textContent = option.textContent;
                    item.appendChild(text);
                    var check = document.createElement("i");
                    check.className = "bi bi-check2";
                    check.setAttribute("aria-hidden", "true");
                    item.appendChild(check);
                    list.appendChild(item);
                    return item;
                });
                sync();
            }

            function open() {
                closeAllCombos(wrap);
                list.hidden = false;
                list.classList.remove("is-dropup");
                wrap.classList.add("is-open");
                button.setAttribute("aria-expanded", "true");
                // Flip the popup above the field when there is not enough room below it.
                var listRect = list.getBoundingClientRect();
                var triggerRect = button.getBoundingClientRect();
                if (listRect.bottom > window.innerHeight - 8 && triggerRect.top > listRect.height + 16) {
                    list.classList.add("is-dropup");
                }
                setActive(Math.max(0, select.selectedIndex));
            }

            function close() {
                if (list.hidden) {
                    return;
                }
                list.hidden = true;
                wrap.classList.remove("is-open");
                button.setAttribute("aria-expanded", "false");
            }

            function choose(index) {
                var option = select.options[index];
                if (option) {
                    select.value = option.value;
                    sync();
                    select.dispatchEvent(new Event("change", { bubbles: true }));
                }
                close();
                button.focus();
            }

            list.addEventListener("click", function (event) {
                var item = event.target.closest(".gh-combo-option");
                if (item) {
                    choose(items.indexOf(item));
                }
            });

            button.addEventListener("click", function () {
                if (list.hidden) {
                    open();
                } else {
                    close();
                }
            });

            button.addEventListener("keydown", function (event) {
                var key = event.key;
                var isOpen = !list.hidden;
                if (key === "ArrowDown" || key === "ArrowUp") {
                    event.preventDefault();
                    if (!isOpen) {
                        open();
                        return;
                    }
                    setActive(activeIndex + (key === "ArrowDown" ? 1 : -1));
                } else if (key === "Home" && isOpen) {
                    event.preventDefault();
                    setActive(0);
                } else if (key === "End" && isOpen) {
                    event.preventDefault();
                    setActive(items.length - 1);
                } else if ((key === "Enter" || key === " ") && isOpen) {
                    event.preventDefault();
                    choose(activeIndex);
                } else if (key === "Escape" && isOpen) {
                    event.preventDefault();
                    close();
                } else if (key === "Tab") {
                    close();
                }
            });

            select.addEventListener("change", sync);
            wrap._closeCombo = close;
            wrap._comboSync = sync;
            select._comboSync = sync;
            select._comboRebuild = build;

            build();
            return wrap;
        }

        combos = Array.prototype.map.call(form.querySelectorAll("[data-combo] select"), enhanceSelect).filter(Boolean);

        document.addEventListener("click", function (event) {
            combos.forEach(function (combo) {
                if (!combo.contains(event.target) && combo._closeCombo) {
                    combo._closeCombo();
                }
            });
        });

        // ---- Dependent Area filter: options follow the selected governorate ----
        // #areaMap holds display-ready options: { "Cairo": [{ "value": "Maadi", "label": "Maadi" }, ...], ... }.
        function areasFor(governorate) {
            if (!governorate) {
                var seen = {};
                var all = [];
                Object.keys(areasByGovernorate).forEach(function (key) {
                    (areasByGovernorate[key] || []).forEach(function (area) {
                        var valueKey = String(area.value).toLowerCase();
                        if (!Object.prototype.hasOwnProperty.call(seen, valueKey)) {
                            seen[valueKey] = true;
                            all.push(area);
                        }
                    });
                });
                return all.sort(function (a, b) { return a.label.localeCompare(b.label); });
            }

            var matchedKey = Object.keys(areasByGovernorate).find(function (key) {
                return key.toLowerCase() === String(governorate).toLowerCase();
            });
            return matchedKey ? (areasByGovernorate[matchedKey] || []) : [];
        }

        // Rebuilds Area options for the selected governorate and keeps `wantedCity` when it still belongs to it.
        function syncAreas(wantedCity) {
            if (!areaCascadeReady) {
                return;
            }
            var areas = areasFor(govSelect.value);
            var previous = wantedCity != null ? String(wantedCity).toLowerCase() : String(areaSelect.value).toLowerCase();

            areaSelect.innerHTML = "";
            var allOption = document.createElement("option");
            allOption.value = "";
            allOption.textContent = allAreaLabel;
            areaSelect.appendChild(allOption);

            // The option value stays as stored (exact match on the server); only the label is formatted.
            areas.forEach(function (area) {
                var option = document.createElement("option");
                option.value = area.value;
                option.textContent = area.label;
                areaSelect.appendChild(option);
            });

            var kept = areas.find(function (area) {
                return String(area.value).toLowerCase() === previous;
            });
            areaSelect.value = kept ? kept.value : "";
            if (areaSelect._comboRebuild) {
                areaSelect._comboRebuild();
            } else if (areaSelect._comboSync) {
                areaSelect._comboSync();
            }
        }

        if (areaCascadeReady) {
            govSelect.addEventListener("change", function () {
                syncAreas(null);
            });
            syncAreas(null);
        }

        // ---- Results counter: animates the "gyms found" number on load and after each update ----
        function animateResultsCount(element, from, to) {
            if (!element) {
                return;
            }
            if (countFrame) {
                window.cancelAnimationFrame(countFrame);
                countFrame = null;
            }
            if (prefersReducedMotion || from === to || typeof window.requestAnimationFrame !== "function") {
                displayedCount = to;
                element.textContent = String(to);
                return;
            }
            var startTime = null;
            var duration = 700;
            function step(timestamp) {
                if (startTime === null) {
                    startTime = timestamp;
                }
                var progress = Math.min(1, (timestamp - startTime) / duration);
                var eased = 1 - Math.pow(1 - progress, 3);
                displayedCount = Math.round(from + (to - from) * eased);
                element.textContent = String(displayedCount);
                if (progress < 1) {
                    countFrame = window.requestAnimationFrame(step);
                } else {
                    countFrame = null;
                    displayedCount = to;
                    element.textContent = String(to);
                }
            }
            countFrame = window.requestAnimationFrame(step);
        }

        // Counts the number in `scope` from `from` up/down to its server-rendered target.
        function animateCountIn(scope, from) {
            var element = scope.querySelector(".gh-results-count strong[data-count-to]");
            if (!element) {
                return;
            }
            var target = parseInt(element.getAttribute("data-count-to"), 10);
            if (isNaN(target)) {
                return;
            }
            element.textContent = String(from);
            animateResultsCount(element, from, target);
        }

        animateCountIn(results, 0);

        // ---- Live results: fetch the same page and swap only the results region ----
        if (!(window.fetch && window.URLSearchParams && window.FormData && window.DOMParser && window.AbortController && window.history && window.history.replaceState)) {
            return;
        }

        var formAction = (form.getAttribute("action") || window.location.pathname).split("#")[0];
        var baseUrl = new URL(formAction, window.location.href);
        var currentController = null;
        var loadingTimer = null;
        var typingTimer = null;
        var lastRequestedUrl = window.location.pathname + window.location.search;

        function canonicalUrl() {
            var params = new URLSearchParams();
            new FormData(form).forEach(function (value, key) {
                value = String(value);
                if (!value) {
                    return;
                }
                if (key === "Sort" && value === "top_rated") {
                    return;
                }
                params.set(key, value);
            });
            var query = params.toString();
            return baseUrl.pathname + (query ? "?" + query : "");
        }

        function updateResetLink() {
            if (resetLink) {
                resetLink.hidden = canonicalUrl() === baseUrl.pathname;
            }
        }

        // Clears every filter back to its default state without leaving the page.
        function resetForm() {
            clearTimeout(typingTimer);
            if (nameInput) {
                nameInput.value = "";
            }
            if (govSelect) {
                govSelect.value = "";
                if (govSelect._comboSync) {
                    govSelect._comboSync();
                }
            }
            if (areaCascadeReady) {
                syncAreas("");
            }
            ratingInputs.forEach(function (input) {
                input.checked = input.value === "";
            });
            if (sortSelect) {
                sortSelect.value = "top_rated";
                if (sortSelect._comboSync) {
                    sortSelect._comboSync();
                }
            }
            applyFormFilters();
        }

        function clearLoading() {
            clearTimeout(loadingTimer);
            form.classList.remove("is-loading");
            results.classList.remove("is-loading");
        }

        function runUpdate(url, options) {
            options = options || {};
            if (currentController) {
                currentController.abort();
            }
            var controller = new AbortController();
            currentController = controller;
            lastRequestedUrl = url;

            clearLoading();
            loadingTimer = setTimeout(function () {
                if (currentController === controller) {
                    form.classList.add("is-loading");
                    results.classList.add("is-loading");
                }
            }, 140);

            fetch(url, {
                headers: { "X-Requested-With": "fetch" },
                credentials: "same-origin",
                signal: controller.signal
            })
                .then(function (response) {
                    if (!response.ok) {
                        throw new Error("Request failed");
                    }
                    return response.text();
                })
                .then(function (html) {
                    if (currentController !== controller) {
                        return;
                    }
                    var doc = new DOMParser().parseFromString(html, "text/html");
                    var nextResults = doc.getElementById("gymsResults");
                    if (!nextResults) {
                        throw new Error("Results region missing");
                    }
                    results.innerHTML = nextResults.innerHTML;
                    if (options.push) {
                        window.history.pushState(null, "", url);
                    } else if (!options.keepUrl) {
                        window.history.replaceState(null, "", url);
                    }
                    clearLoading();
                    updateResetLink();
                    animateCountIn(results, displayedCount);
                    if (options.scrollToGyms) {
                        gymsSection.scrollIntoView({ behavior: prefersReducedMotion ? "auto" : "smooth", block: "start" });
                    }
                })
                .catch(function (error) {
                    if (error && error.name === "AbortError") {
                        return;
                    }
                    if (currentController !== controller) {
                        return;
                    }
                    clearLoading();
                    window.location.href = url; // Graceful fallback to a normal navigation.
                });
        }

        function applyFormFilters() {
            clearTimeout(typingTimer);
            updateResetLink();
            var url = canonicalUrl();
            if (url === lastRequestedUrl) {
                return;
            }
            runUpdate(url, { push: false });
        }

        // Query keys can be PascalCase (from the form) or lowercase (from generated links),
        // and model binding on the server is case-insensitive, so read them the same way here.
        function readParam(params, name) {
            var wanted = name.toLowerCase();
            var found = null;
            params.forEach(function (value, key) {
                if (found === null && key.toLowerCase() === wanted) {
                    found = value;
                }
            });
            return found;
        }

        // Keeps the filter controls in sync when the URL changes from chips, pagination or history.
        function syncFormFromUrl(search) {
            clearTimeout(typingTimer);
            var params = new URLSearchParams(search || "");
            if (nameInput) {
                nameInput.value = readParam(params, "GymName") || "";
            }
            if (govSelect) {
                var governorate = readParam(params, "Governorate") || "";
                govSelect.value = governorate;
                if (govSelect.value !== governorate) {
                    govSelect.value = "";
                }
                if (govSelect._comboSync) {
                    govSelect._comboSync();
                }
            }
            if (areaCascadeReady) {
                syncAreas(readParam(params, "City") || "");
            }
            var rating = readParam(params, "MinRating") || "";
            ratingInputs.forEach(function (input) {
                input.checked = input.value === rating;
            });
            if (sortSelect) {
                var sort = readParam(params, "Sort") || "top_rated";
                sortSelect.value = sort;
                if (sortSelect.value !== sort) {
                    sortSelect.value = "top_rated";
                }
                if (sortSelect._comboSync) {
                    sortSelect._comboSync();
                }
            }
            updateResetLink();
        }

        // The Search button (or Enter in the name field) applies the gym name, governorate,
        // area and every other filter immediately, then brings the matching results into view.
        form.addEventListener("submit", function (event) {
            event.preventDefault();
            clearTimeout(typingTimer);
            updateResetLink();
            runUpdate(canonicalUrl(), { push: false, scrollToGyms: true });
        });

        if (resetLink) {
            resetLink.addEventListener("click", function (event) {
                event.preventDefault();
                resetForm();
            });
        }

        form.addEventListener("change", function (event) {
            if (event.target === nameInput) {
                return; // Typing is handled below; pressing Enter submits the form.
            }
            applyFormFilters();
        });

        if (nameInput) {
            nameInput.addEventListener("input", function () {
                clearTimeout(typingTimer);
                typingTimer = setTimeout(applyFormFilters, 550);
            });
        }

        // Filter chips, "Clear all", "Edit filters"-style links, pagination and the empty-state reset
        // stay on this page: update the results and URL without a full reload.
        results.addEventListener("click", function (event) {
            var link = event.target.closest("a");
            if (!link || !results.contains(link)) {
                return;
            }
            var href = link.getAttribute("href");
            if (!href || href.charAt(0) === "#") {
                return;
            }
            if (event.defaultPrevented || event.button !== 0 || event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) {
                return;
            }
            if (link.target && link.target !== "_self") {
                return;
            }
            var url = new URL(link.href, window.location.href);
            if (url.origin !== window.location.origin || url.pathname !== baseUrl.pathname) {
                return;
            }
            event.preventDefault();
            syncFormFromUrl(url.search);
            window.history.pushState(null, "", url.pathname + url.search + url.hash);
            runUpdate(url.pathname + url.search, { push: false, keepUrl: true, scrollToGyms: true });
        });

        window.addEventListener("popstate", function () {
            syncFormFromUrl(window.location.search);
            runUpdate(window.location.pathname + window.location.search, { push: false, keepUrl: true });
        });
    });

    // Back-to-top button: appears after scrolling down and scrolls smoothly to the top.
    document.addEventListener("DOMContentLoaded", function () {
        var button = document.querySelector("[data-to-top]");
        if (!button) {
            return;
        }

        var ticking = false;

        function update() {
            ticking = false;
            button.classList.toggle("is-visible", window.scrollY > 480);
        }

        window.addEventListener("scroll", function () {
            if (!ticking) {
                ticking = true;
                window.requestAnimationFrame(update);
            }
        }, { passive: true });

        button.addEventListener("click", function () {
            var reduceMotion = window.matchMedia && window.matchMedia("(prefers-reduced-motion: reduce)").matches;
            window.scrollTo({ top: 0, behavior: reduceMotion ? "auto" : "smooth" });
        });

        update();
    });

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

                var theme = swalTheme();
                Swal.fire({
                    title: form.dataset.confirmTitle || "Are you sure?",
                    text: form.dataset.confirmText || "You won't be able to recover this item!",
                    icon: "warning",
                    showCancelButton: true,
                    confirmButtonColor: "#e50914",
                    cancelButtonColor: "#6c757d",
                    confirmButtonText: form.dataset.confirmButton || "Yes, delete it!",
                    cancelButtonText: "Cancel",
                    background: theme.background,
                    color: theme.color,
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
        var theme = swalTheme();
        Swal.fire({
            icon: icon || "warning",
            title: title || "",
            text: text || "",
            confirmButtonColor: "#e50914",
            background: theme.background,
            color: theme.color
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
