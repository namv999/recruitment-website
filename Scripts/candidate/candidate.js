/**
 * Scripts/candidate/candidate.js
 * Module: Candidate Profiles & Resumes
 */
(function () {
    'use strict';

    var fileInput = document.getElementById('avatarFile');
    var preview = document.getElementById('candidateAvatarPreview');
    if (!fileInput || !preview) return;

    var removeCheckbox = document.getElementById('RemoveAvatar');
    var errorMessage = document.getElementById('avatarFileClientError');
    var currentSource = preview.getAttribute('data-current-src') || '';
    var fullName = preview.getAttribute('data-full-name') || '';
    var altText = preview.getAttribute('data-avatar-alt') || 'Ảnh đại diện';
    var previewObjectUrl = null;
    var maxFileSize = 2 * 1024 * 1024;
    var allowedExtensions = ['.jpg', '.jpeg', '.png', '.webp'];

    function releasePreviewUrl() {
        if (previewObjectUrl && window.URL && window.URL.revokeObjectURL) {
            window.URL.revokeObjectURL(previewObjectUrl);
        }
        previewObjectUrl = null;
    }

    function renderAvatar(source) {
        while (preview.firstChild) {
            preview.removeChild(preview.firstChild);
        }

        if (source) {
            var image = document.createElement('img');
            image.className = 'cand-avatar cand-avatar-lg';
            image.src = source;
            image.alt = altText;
            preview.appendChild(image);
            return;
        }

        var words = fullName.trim().split(/\s+/);
        var initial = words.length && words[0] ? words[words.length - 1].charAt(0).toUpperCase() : '?';
        var fallback = document.createElement('span');
        fallback.className = 'cand-avatar cand-avatar-lg cand-avatar-fallback';
        fallback.setAttribute('aria-label', altText);
        fallback.textContent = initial;
        preview.appendChild(fallback);
    }

    function showError(message) {
        if (!errorMessage) return;
        errorMessage.textContent = message;
        errorMessage.hidden = false;
    }

    function clearError() {
        if (!errorMessage) return;
        errorMessage.textContent = '';
        errorMessage.hidden = true;
    }

    fileInput.addEventListener('change', function () {
        if (removeCheckbox) removeCheckbox.checked = false;

        var file = fileInput.files && fileInput.files.length ? fileInput.files[0] : null;
        if (!file) {
            clearError();
            releasePreviewUrl();
            renderAvatar(currentSource);
            return;
        }

        var extension = file.name.substring(file.name.lastIndexOf('.')).toLowerCase();
        if (allowedExtensions.indexOf(extension) < 0) {
            fileInput.value = '';
            showError('Ảnh đại diện chỉ chấp nhận .jpg, .jpeg, .png, .webp.');
            releasePreviewUrl();
            renderAvatar(currentSource);
            return;
        }

        if (file.size > maxFileSize) {
            fileInput.value = '';
            showError('Ảnh đại diện tối đa 2 MB.');
            releasePreviewUrl();
            renderAvatar(currentSource);
            return;
        }

        clearError();
        releasePreviewUrl();
        if (window.URL && window.URL.createObjectURL) {
            previewObjectUrl = window.URL.createObjectURL(file);
            renderAvatar(previewObjectUrl);
        }
    });

    if (removeCheckbox) {
        removeCheckbox.addEventListener('change', function () {
            if (removeCheckbox.checked) {
                fileInput.value = '';
                clearError();
                releasePreviewUrl();
                renderAvatar('');
                return;
            }

            renderAvatar(currentSource);
        });
    }
})();
