/**
 * Scripts/site.js
 * JavaScript dùng chung cho toàn bộ website tuyển dụng
 * Tuân thủ CONVENTIONS.md và .agents/skills/antigravity-design-expert/SKILL.md
 */

document.addEventListener('DOMContentLoaded', function () {
    'use strict';

    // 1. Sticky Navbar Scroll Effect (add subtle shadow when scrolled)
    var navbar = document.querySelector('.navbar-site');
    if (navbar) {
        var handleScroll = function () {
            if (window.scrollY > 10) {
                navbar.classList.add('scrolled');
            } else {
                navbar.classList.remove('scrolled');
            }
        };
        window.addEventListener('scroll', handleScroll, { passive: true });
        handleScroll();
    }

    // 2. Auto-dismiss Flash Alerts
    var flashAlerts = document.querySelectorAll('.flash-alert[data-auto-dismiss="true"]');
    flashAlerts.forEach(function (alertElem) {
        setTimeout(function () {
            alertElem.style.transition = 'opacity 0.3s ease, transform 0.3s ease';
            alertElem.style.opacity = '0';
            alertElem.style.transform = 'translateY(-6px)';
            setTimeout(function () {
                if (alertElem.parentNode) {
                    alertElem.parentNode.removeChild(alertElem);
                }
            }, 300);
        }, 5000);
    });

    // 3. Manual Dismiss for Alerts
    document.addEventListener('click', function (e) {
        var dismissBtn = e.target.closest('[data-dismiss="flash-alert"]');
        if (dismissBtn) {
            var alertBox = dismissBtn.closest('.flash-alert');
            if (alertBox) {
                alertBox.style.transition = 'opacity 0.2s ease, transform 0.2s ease';
                alertBox.style.opacity = '0';
                alertBox.style.transform = 'translateY(-6px)';
                setTimeout(function () {
                    if (alertBox.parentNode) {
                        alertBox.parentNode.removeChild(alertBox);
                    }
                }, 200);
            }
        }
    });

    // 4. Highlight Active Navigation Links based on URL
    var currentPath = window.location.pathname.toLowerCase();
    var navLinks = document.querySelectorAll('.navbar-nav .nav-link-site');
    navLinks.forEach(function (link) {
        var href = link.getAttribute('href');
        if (href) {
            var linkPath = href.toLowerCase();
            if ((currentPath === '/' && (linkPath === '/' || linkPath.endsWith('/home') || linkPath.endsWith('/home/index'))) ||
                (linkPath !== '/' && currentPath.indexOf(linkPath) === 0)) {
                link.classList.add('active');
            }
        }
    });

    // 5. Initialize Bootstrap Tooltips if Bootstrap JS is loaded
    if (typeof bootstrap !== 'undefined' && bootstrap.Tooltip) {
        var tooltipTriggerList = [].slice.call(document.querySelectorAll('[data-bs-toggle="tooltip"]'));
        tooltipTriggerList.map(function (tooltipTriggerEl) {
            return new bootstrap.Tooltip(tooltipTriggerEl);
        });
    }

    // 6. Multi-level Navigation (.nav-*)
    // Mobile (<992px): Bấm liên kết toggle thì preventDefault và bật/tắt class .is-open để xổ accordion
    var navDropdownToggles = document.querySelectorAll('.nav-dropdown .nav-dropdown-toggle');
    navDropdownToggles.forEach(function (toggle) {
        toggle.addEventListener('click', function (e) {
            var isMobile = window.matchMedia('(max-width: 991.98px)').matches || window.innerWidth < 992;
            if (isMobile) {
                e.preventDefault();
                var parentNav = toggle.closest('.nav-dropdown');
                if (parentNav) {
                    var isAlreadyOpen = parentNav.classList.contains('is-open');
                    // Đóng các dropdown khác trên mobile accordion
                    document.querySelectorAll('.nav-dropdown.is-open').forEach(function (other) {
                        if (other !== parentNav) {
                            other.classList.remove('is-open');
                            var otherToggle = other.querySelector('.nav-dropdown-toggle');
                            if (otherToggle) otherToggle.setAttribute('aria-expanded', 'false');
                        }
                    });
                    if (isAlreadyOpen) {
                        parentNav.classList.remove('is-open');
                        toggle.setAttribute('aria-expanded', 'false');
                    } else {
                        parentNav.classList.add('is-open');
                        toggle.setAttribute('aria-expanded', 'true');
                    }
                }
            }
        });
    });

    // Close open nav dropdowns when clicking outside
    document.addEventListener('click', function (e) {
        if (!e.target.closest('.nav-dropdown')) {
            document.querySelectorAll('.nav-dropdown.is-open').forEach(function (item) {
                item.classList.remove('is-open');
                var toggle = item.querySelector('.nav-dropdown-toggle');
                if (toggle) toggle.setAttribute('aria-expanded', 'false');
            });
        }
    });

    // Desktop & Keyboard: Esc to close
    document.addEventListener('keydown', function (e) {
        if (e.key === 'Escape') {
            var activeNav = document.activeElement && document.activeElement.closest('.nav-dropdown');
            if (activeNav) {
                activeNav.classList.remove('is-open');
                var toggle = activeNav.querySelector('.nav-dropdown-toggle');
                if (toggle) {
                    toggle.setAttribute('aria-expanded', 'false');
                    toggle.focus();
                }
            }
        }
    });

    // 7. Floating Action Button (FAB) Support (.fab-*)
    var fabContainer = document.getElementById('fabSupport');
    var fabToggle = document.getElementById('fabToggle');
    var fabScrollTop = document.getElementById('fabScrollTop');

    if (fabContainer && fabToggle) {
        fabToggle.addEventListener('click', function (e) {
            e.stopPropagation();
            var isActive = fabContainer.classList.toggle('is-active');
            fabToggle.setAttribute('aria-expanded', isActive ? 'true' : 'false');
            var fabMenu = document.getElementById('fabMenu');
            if (fabMenu) fabMenu.setAttribute('aria-hidden', isActive ? 'false' : 'true');
        });

        // Click outside closes FAB
        document.addEventListener('click', function (e) {
            if (!fabContainer.contains(e.target)) {
                fabContainer.classList.remove('is-active');
                fabToggle.setAttribute('aria-expanded', 'false');
                var fabMenu = document.getElementById('fabMenu');
                if (fabMenu) fabMenu.setAttribute('aria-hidden', 'true');
            }
        });

        // Esc key closes FAB
        document.addEventListener('keydown', function (e) {
            if (e.key === 'Escape' && fabContainer.classList.contains('is-active')) {
                fabContainer.classList.remove('is-active');
                fabToggle.setAttribute('aria-expanded', 'false');
                fabToggle.focus();
            }
        });
    }

    if (fabScrollTop) {
        fabScrollTop.addEventListener('click', function () {
            window.scrollTo({
                top: 0,
                behavior: 'smooth'
            });
            if (fabContainer) {
                fabContainer.classList.remove('is-active');
                if (fabToggle) fabToggle.setAttribute('aria-expanded', 'false');
            }
        });
    }
});
