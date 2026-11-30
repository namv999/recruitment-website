/**
 * Scripts/job/job-gallery.js
 * Module: Job Gallery & Lightbox (ChoTot compact style)
 * Version: 2
 * Compact thumbnails on page, full-screen lightbox on click with prev/next and Esc.
 */
(function () {
    'use strict';

    function initGallery() {
        var galleryEl = document.getElementById('jobGallery');
        if (!galleryEl) return;

        var thumbEls = galleryEl.querySelectorAll('.job-gallery-chotot-thumb, .job-gallery-thumb');
        if (!thumbEls || thumbEls.length === 0) return;

        // Extract items safely from DOM attributes (no innerHTML with user data)
        var items = [];
        for (var i = 0; i < thumbEls.length; i++) {
            var el = thumbEls[i];
            items.push({
                url: el.getAttribute('data-url') || '',
                caption: el.getAttribute('data-caption') || '',
                alt: el.getAttribute('data-alt') || ''
            });
        }

        if (items.length === 0) return;

        var currentIndex = 0;
        var lightboxEl = null;
        var lightboxImg = null;
        var lightboxCaption = null;
        var lightboxCounter = null;
        var lastFocusedElement = null;

        function updateLightboxView(index) {
            if (!lightboxEl) return;
            var item = items[index];
            if (!item) return;

            if (lightboxImg) {
                lightboxImg.src = item.url;
                lightboxImg.alt = item.alt;
            }

            if (lightboxCaption) {
                lightboxCaption.textContent = item.caption;
            }

            if (lightboxCounter) {
                lightboxCounter.textContent = (index + 1) + ' / ' + items.length;
            }
        }

        function goTo(index) {
            if (items.length <= 1) return;
            if (index < 0) {
                index = items.length - 1;
            } else if (index >= items.length) {
                index = 0;
            }
            currentIndex = index;
            updateLightboxView(currentIndex);
        }

        // Safe DOM creation for Lightbox modal
        function createSvgIcon(points, isPolyline) {
            var svg = document.createElementNS('http://www.w3.org/2000/svg', 'svg');
            svg.setAttribute('width', '24');
            svg.setAttribute('height', '24');
            svg.setAttribute('viewBox', '0 0 24 24');
            svg.setAttribute('fill', 'none');
            svg.setAttribute('stroke', 'currentColor');
            svg.setAttribute('stroke-width', '2.5');
            svg.setAttribute('stroke-linecap', 'round');
            svg.setAttribute('stroke-linejoin', 'round');
            svg.setAttribute('aria-hidden', 'true');

            if (isPolyline) {
                var poly = document.createElementNS('http://www.w3.org/2000/svg', 'polyline');
                poly.setAttribute('points', points);
                svg.appendChild(poly);
            } else {
                // Cross / Close icon
                var l1 = document.createElementNS('http://www.w3.org/2000/svg', 'line');
                l1.setAttribute('x1', '18');
                l1.setAttribute('y1', '6');
                l1.setAttribute('x2', '6');
                l1.setAttribute('y2', '18');
                var l2 = document.createElementNS('http://www.w3.org/2000/svg', 'line');
                l2.setAttribute('x1', '6');
                l2.setAttribute('y1', '6');
                l2.setAttribute('x2', '18');
                l2.setAttribute('y2', '18');
                svg.appendChild(l1);
                svg.appendChild(l2);
            }
            return svg;
        }

        function buildLightbox() {
            if (lightboxEl) return;

            lightboxEl = document.createElement('div');
            lightboxEl.className = 'job-gallery-lightbox';
            lightboxEl.setAttribute('role', 'dialog');
            lightboxEl.setAttribute('aria-modal', 'true');
            lightboxEl.setAttribute('aria-label', 'Xem ảnh toàn màn hình');
            lightboxEl.tabIndex = -1;

            // Header (Counter + Close button)
            var header = document.createElement('div');
            header.className = 'job-gallery-lightbox-header';

            lightboxCounter = document.createElement('span');
            lightboxCounter.className = 'job-gallery-lightbox-counter';

            var closeBtn = document.createElement('button');
            closeBtn.type = 'button';
            closeBtn.className = 'job-gallery-lightbox-close';
            closeBtn.setAttribute('aria-label', 'Đóng toàn màn hình (Esc)');
            closeBtn.title = 'Đóng (Esc)';
            closeBtn.appendChild(createSvgIcon('', false));
            closeBtn.addEventListener('click', closeLightbox);

            header.appendChild(lightboxCounter);
            header.appendChild(closeBtn);

            // Stage (Image + Prev + Next)
            var stage = document.createElement('div');
            stage.className = 'job-gallery-lightbox-stage';

            lightboxImg = document.createElement('img');
            lightboxImg.className = 'job-gallery-lightbox-img';

            stage.appendChild(lightboxImg);

            if (items.length > 1) {
                var lbPrev = document.createElement('button');
                lbPrev.type = 'button';
                lbPrev.className = 'job-gallery-lightbox-nav job-gallery-lightbox-prev';
                lbPrev.setAttribute('aria-label', 'Ảnh trước (Mũi tên trái)');
                lbPrev.title = 'Ảnh trước (Mũi tên trái)';
                lbPrev.appendChild(createSvgIcon('15 18 9 12 15 6', true));
                lbPrev.addEventListener('click', function (e) {
                    e.stopPropagation();
                    goTo(currentIndex - 1);
                });
                stage.appendChild(lbPrev);

                var lbNext = document.createElement('button');
                lbNext.type = 'button';
                lbNext.className = 'job-gallery-lightbox-nav job-gallery-lightbox-next';
                lbNext.setAttribute('aria-label', 'Ảnh sau (Mũi tên phải)');
                lbNext.title = 'Ảnh sau (Mũi tên phải)';
                lbNext.appendChild(createSvgIcon('9 18 15 12 9 6', true));
                lbNext.addEventListener('click', function (e) {
                    e.stopPropagation();
                    goTo(currentIndex + 1);
                });
                stage.appendChild(lbNext);
            }

            // Footer (Caption)
            var footer = document.createElement('div');
            footer.className = 'job-gallery-lightbox-footer';

            lightboxCaption = document.createElement('p');
            lightboxCaption.className = 'job-gallery-lightbox-caption';
            footer.appendChild(lightboxCaption);

            // Assemble modal
            lightboxEl.appendChild(header);
            lightboxEl.appendChild(stage);
            lightboxEl.appendChild(footer);

            // Close when clicking outside image / buttons
            lightboxEl.addEventListener('click', function (e) {
                if (e.target === lightboxEl || e.target === stage) {
                    closeLightbox();
                }
            });

            document.body.appendChild(lightboxEl);
        }

        function openLightbox(index) {
            if (typeof index === 'number') {
                currentIndex = index;
            }
            lastFocusedElement = document.activeElement;
            buildLightbox();
            updateLightboxView(currentIndex);
            lightboxEl.classList.add('is-open');
            document.body.classList.add('job-gallery-locked');
            lightboxEl.focus();
        }

        function closeLightbox() {
            if (!lightboxEl) return;
            lightboxEl.classList.remove('is-open');
            document.body.classList.remove('job-gallery-locked');
            if (lastFocusedElement && typeof lastFocusedElement.focus === 'function') {
                lastFocusedElement.focus();
            }
        }

        // Attach click handlers to all compact thumbnails
        for (var k = 0; k < thumbEls.length; k++) {
            (function (idx) {
                thumbEls[idx].addEventListener('click', function (e) {
                    e.preventDefault();
                    openLightbox(idx);
                });
            })(k);
        }

        // Global keyboard navigation
        document.addEventListener('keydown', function (e) {
            var isLightboxOpen = lightboxEl && lightboxEl.classList.contains('is-open');
            if (!isLightboxOpen) return;

            if (e.key === 'Escape') {
                e.preventDefault();
                closeLightbox();
                return;
            }

            if (items.length > 1) {
                if (e.key === 'ArrowLeft') {
                    e.preventDefault();
                    goTo(currentIndex - 1);
                } else if (e.key === 'ArrowRight') {
                    e.preventDefault();
                    goTo(currentIndex + 1);
                }
            }
        });
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', initGallery);
    } else {
        initGallery();
    }
})();
