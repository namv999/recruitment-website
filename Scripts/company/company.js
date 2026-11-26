/**
 * Scripts/company/company.js
 * Module: Company & Employer
 * Rules: Client-side UI interactions only (NO ajax/fetch/XMLHttpRequest)
 */
(function () {
    'use strict';

    document.addEventListener('DOMContentLoaded', function () {
        initLogoPreview();
        initCharCounter();
    });

    /**
     * Preview uploaded logo file using FileReader
     */
    function initLogoPreview() {
        var fileInput = document.getElementById('logoFile');
        var previewWrapper = document.getElementById('newLogoPreviewWrapper');
        var previewImg = document.getElementById('newLogoPreview');
        var removeCheckbox = document.getElementById('RemoveLogo');
        var currentLogoImg = document.getElementById('currentLogoImg');

        if (fileInput && previewWrapper && previewImg) {
            fileInput.addEventListener('change', function () {
                var file = fileInput.files && fileInput.files[0];
                if (file) {
                    // Check if file is an image
                    if (!file.type.match(/^image\//)) {
                        previewWrapper.style.display = 'none';
                        return;
                    }

                    var reader = new FileReader();
                    reader.onload = function (e) {
                        previewImg.src = e.target.result;
                        previewWrapper.style.display = 'block';

                        // If "Remove logo" was checked, uncheck it since a new logo was uploaded
                        if (removeCheckbox && removeCheckbox.checked) {
                            removeCheckbox.checked = false;
                            if (currentLogoImg) {
                                currentLogoImg.classList.remove('company-logo-deleted');
                            }
                        }
                    };
                    reader.readAsDataURL(file);
                } else {
                    previewWrapper.style.display = 'none';
                    previewImg.src = '#';
                }
            });
        }

        if (removeCheckbox && currentLogoImg) {
            removeCheckbox.addEventListener('change', function () {
                if (removeCheckbox.checked) {
                    currentLogoImg.classList.add('company-logo-deleted');
                    // Reset file input if user checked "Remove logo"
                    if (fileInput) {
                        fileInput.value = '';
                    }
                    if (previewWrapper) {
                        previewWrapper.style.display = 'none';
                    }
                } else {
                    currentLogoImg.classList.remove('company-logo-deleted');
                }
            });
        }
    }

    /**
     * Character counter for description textarea
     */
    function initCharCounter() {
        var textarea = document.getElementById('companyDescription');
        var counter = document.getElementById('companyCharCount');

        if (textarea && counter) {
            var max = parseInt(textarea.getAttribute('maxlength'), 10) || 5000;

            var updateCount = function () {
                var currentLen = textarea.value.length;
                counter.textContent = currentLen + ' / ' + max + ' ký tự';
                if (currentLen >= max) {
                    counter.classList.add('text-danger');
                } else {
                    counter.classList.remove('text-danger');
                }
            };

            textarea.addEventListener('input', updateCount);
            textarea.addEventListener('change', updateCount);
            // Initial call
            updateCount();
        }
    }
})();
