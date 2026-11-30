/**
 * Scripts/job/job.js
 * Module: Job Listings & Search
 */
(function () {
    'use strict';

    // Form có thuộc tính data-confirm="..." sẽ hỏi xác nhận trước khi gửi (Tạm dừng / Đóng / Mở lại tin)
    document.addEventListener('submit', function (e) {
        var form = e.target;
        if (!form || typeof form.getAttribute !== 'function') return;

        var message = form.getAttribute('data-confirm');
        if (message && !window.confirm(message)) {
            e.preventDefault();
        }
    });

    // ---- Ô nhập ngày dd/mm/yyyy (form đăng / sửa tin) ----
    // Ô hiển thị: [data-date-input]. Ô ẩn (id = data-date-target) giữ giá trị yyyy-MM-dd để gửi lên server,
    // nên không phụ thuộc ngôn ngữ trình duyệt hay culture của server.
    function pad(n) { return (n < 10 ? '0' : '') + n; }

    function toIso(text) {
        var m = /^(\d{2})\/(\d{2})\/(\d{4})$/.exec(text);
        if (!m) return null;

        var day = parseInt(m[1], 10), month = parseInt(m[2], 10), year = parseInt(m[3], 10);
        var date = new Date(year, month - 1, day);
        if (date.getFullYear() !== year || date.getMonth() !== month - 1 || date.getDate() !== day) return null;

        return year + '-' + pad(month) + '-' + pad(day);
    }

    function autoSlash(value) {
        var digits = value.replace(/\D/g, '').slice(0, 8);
        var out = digits.slice(0, 2);
        if (digits.length > 2) out += '/' + digits.slice(2, 4);
        if (digits.length > 4) out += '/' + digits.slice(4);
        return out;
    }

    function setupDateInput(input) {
        var target = document.getElementById(input.getAttribute('data-date-target'));
        var error = input.parentNode.querySelector('[data-date-error]');
        if (!target) return;

        function showError(message) {
            if (!error) return;
            error.textContent = message;
            error.hidden = false;
        }

        function clearError() {
            if (!error) return;
            error.textContent = '';
            error.hidden = true;
        }

        // Đồng bộ ô ẩn; trả về false nếu người dùng đã nhập nhưng không phải ngày hợp lệ
        function sync() {
            var text = input.value.trim();
            if (text === '') {
                target.value = '';
                clearError();
                return true;
            }

            var iso = toIso(text);
            if (iso) {
                target.value = iso;
                clearError();
                return true;
            }

            target.value = '';
            return false;
        }

        input.addEventListener('input', function () {
            input.value = autoSlash(input.value);
            if (input.value.length === 10) {
                sync();
            } else {
                target.value = '';
            }
        });

        input.addEventListener('blur', function () {
            if (!sync()) showError('Ngày không hợp lệ. Nhập theo dạng dd/mm/yyyy, ví dụ 31/12/2026.');
        });

        if (input.form) {
            input.form.addEventListener('submit', function (e) {
                if (!sync()) {
                    e.preventDefault();
                    showError('Ngày không hợp lệ. Nhập theo dạng dd/mm/yyyy, ví dụ 31/12/2026.');
                    input.focus();
                }
            });
        }
    }

    Array.prototype.forEach.call(document.querySelectorAll('[data-date-input]'), setupDateInput);

    var jobGallery = document.querySelector('[data-job-gallery]');
    if (jobGallery) {
        var galleryInput = jobGallery.querySelector('input[name="GalleryImages"]');
        var galleryCount = jobGallery.querySelector('[data-job-gallery-count]');
        var existingCount = parseInt(jobGallery.getAttribute('data-existing-count') || '0', 10);

        function updateGalleryCount() {
            var removed = jobGallery.querySelectorAll('[data-job-gallery-remove]:checked').length;
            var added = galleryInput && galleryInput.files ? galleryInput.files.length : 0;
            if (galleryCount) galleryCount.textContent = Math.max(0, existingCount - removed) + added + '/8 ảnh';
        }

        if (galleryInput) galleryInput.addEventListener('change', updateGalleryCount);
        jobGallery.addEventListener('change', function (event) {
            if (event.target && event.target.matches('[data-job-gallery-remove]')) updateGalleryCount();
        });
        updateGalleryCount();
    }

    // Keep the criteria rows in sync with the existing shared skill selector.
    var criteriaPanel = document.querySelector('[data-job-skill-criteria]');
    if (criteriaPanel) {
        var criteriaRows = criteriaPanel.querySelector('[data-job-skill-criteria-rows]');

        function findCriteriaRow(skillId) {
            return criteriaRows.querySelector('[data-job-skill-criteria-row][data-skill-id="' + skillId + '"]');
        }

        function renumberCriteriaRows() {
            Array.prototype.forEach.call(criteriaRows.querySelectorAll('[data-job-skill-criteria-row]'), function (row, index) {
                Array.prototype.forEach.call(row.querySelectorAll('[name]'), function (field) {
                    field.name = field.name.replace(/SkillCriteria\[\d+\]/, 'SkillCriteria[' + index + ']');
                });
            });
        }

        function addCriteriaRow(checkbox) {
            var skillId = checkbox.value;
            if (findCriteriaRow(skillId)) return;

            var row = document.createElement('tr');
            row.setAttribute('data-job-skill-criteria-row', '');
            row.setAttribute('data-skill-id', skillId);

            var skillCell = document.createElement('td');
            skillCell.appendChild(document.createTextNode(checkbox.nextElementSibling ? checkbox.nextElementSibling.textContent.trim() : ''));
            var skillIdInput = document.createElement('input');
            skillIdInput.type = 'hidden';
            skillIdInput.name = 'SkillCriteria[0].SkillId';
            skillIdInput.value = skillId;
            skillCell.appendChild(skillIdInput);
            row.appendChild(skillCell);

            var importanceCell = document.createElement('td');
            var importance = document.createElement('select');
            importance.className = 'form-select form-select-sm';
            importance.name = 'SkillCriteria[0].Importance';
            [
                [criteriaPanel.getAttribute('data-required-value'), 'Bắt buộc'],
                [criteriaPanel.getAttribute('data-preferred-value'), 'Ưu tiên'],
                [criteriaPanel.getAttribute('data-nice-to-have-value'), 'Có thì tốt']
            ].forEach(function (entry) {
                var option = document.createElement('option');
                option.value = entry[0];
                option.textContent = entry[1];
                importance.appendChild(option);
            });
            importanceCell.appendChild(importance);
            row.appendChild(importanceCell);

            function addNumberCell(fieldName, defaultValue, min, max, step) {
                var cell = document.createElement('td');
                var input = document.createElement('input');
                input.className = 'form-control form-control-sm';
                input.type = 'number';
                input.name = 'SkillCriteria[0].' + fieldName;
                input.value = defaultValue;
                input.min = min;
                if (max !== null) input.max = max;
                input.step = step;
                input.required = true;
                cell.appendChild(input);
                row.appendChild(cell);
            }

            addNumberCell('Weight', '5', '1', '10', '1');
            addNumberCell('MinProficiency', '1', '1', '5', '1');
            addNumberCell('MinYears', '0', '0', null, '0.5');
            criteriaRows.appendChild(row);
            renumberCriteriaRows();
        }

        function syncCriteriaRows() {
            var checkboxes = document.querySelectorAll('[data-skill-selector] input[name="SelectedSkillIds"]');
            Array.prototype.forEach.call(checkboxes, function (checkbox) {
                if (checkbox.checked) {
                    addCriteriaRow(checkbox);
                } else {
                    var row = findCriteriaRow(checkbox.value);
                    if (row) row.parentNode.removeChild(row);
                }
            });
            renumberCriteriaRows();
        }

        document.addEventListener('change', function (event) {
            if (event.target && event.target.matches('[data-skill-selector] input[name="SelectedSkillIds"]'))
                syncCriteriaRows();
        });

        syncCriteriaRows();
    }
})();
