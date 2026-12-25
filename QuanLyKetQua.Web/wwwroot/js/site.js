// Xử lý chung cho mọi module: tải danh sách, lọc, phân trang, modal thêm/sửa, xóa, import.
$(function () {
    const $list = $('#list');
    const $filter = $('#filter');
    const modal = new bootstrap.Modal('#appModal');
    const confirmModal = new bootstrap.Modal('#confirmModal');
    let page = 1;
    let request = null;
    let timer = null;
    let deleteUrl = null;

    function toast(message, type = 'success') {
        const $toast = $('<div class="toast align-items-center border-0" role="alert"><div class="d-flex"><div class="toast-body"></div>' +
            '<button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast" aria-label="Đóng"></button></div></div>');
        $toast.addClass('text-bg-' + type).find('.toast-body').text(message);
        $('#toasts').append($toast);
        $toast.on('hidden.bs.toast', () => $toast.remove());
        new bootstrap.Toast($toast[0], { delay: 4000 }).show();
    }

    function failed(xhr, status) {
        if (status === 'abort') return;
        if (xhr.status === 401) { window.location.href = '/Account/Login'; return; }
        const messages = { 403: 'Bạn không có quyền thực hiện thao tác này.', 404: 'Dữ liệu không còn tồn tại.' };
        toast(messages[xhr.status] || 'Có lỗi xảy ra, vui lòng thử lại.', 'danger');
    }

    function load() {
        if (!$list.length) return;
        if (request) request.abort();
        const data = $filter.serializeArray();
        data.push({ name: 'page', value: page });
        request = $.get($list.data('url'), data)
            .done(html => {
                $list.html(html);
                page = $list.find('[data-current-page]').data('current-page') || 1;
            })
            .fail(failed);
    }

    function reload() { page = 1; load(); }

    $filter.on('submit', e => { e.preventDefault(); reload(); });
    $filter.on('change', 'select, input[type=date]', reload);
    $filter.on('input', 'input[type=search]', () => { clearTimeout(timer); timer = setTimeout(reload, 350); });
    $filter.on('reset', () => setTimeout(reload));

    $(document).on('click', '[data-page]', function (e) {
        e.preventDefault();
        page = $(this).data('page');
        load();
    });

    $(document).on('click', '[data-modal]', function () {
        $.get($(this).data('modal'))
            .done(html => { $('#appModal .modal-content').html(html); modal.show(); })
            .fail(failed);
    });

    function showErrors($form, result) {
        const rest = [];
        $.each(result.errors || {}, (field, message) => {
            const $input = $form.find('[name="' + field + '"]');
            const $feedback = $form.find('[data-error="' + field + '"]');
            if ($feedback.length) {
                $input.addClass('is-invalid');
                $feedback.text(message).addClass('d-block');
            } else {
                rest.push(message);
            }
        });
        const general = result.errors ? rest.join(' ') : result.message;
        $form.find('[data-form-error]').text(general).toggleClass('d-none', !general);
    }

    function showImport($form, result) {
        const hasErrors = result.errors && result.errors.length > 0;
        const type = !result.ok ? 'danger' : hasErrors ? 'warning' : 'success';
        const $alert = $('<div class="alert mb-0"></div>').addClass('alert-' + type).append($('<div></div>').text(result.message));
        if (hasErrors) {
            const $items = $('<ul class="mb-0 mt-2"></ul>');
            result.errors.forEach(error => $items.append($('<li></li>').text(error)));
            $alert.append($items);
        }
        $form.find('[data-import-result]').empty().append($alert);
        if (result.ok) load();
    }

    $(document).on('submit', 'form[data-ajax]', function (e) {
        e.preventDefault();
        const $form = $(this);
        const $button = $form.find('[type=submit]').prop('disabled', true);
        $form.find('.is-invalid').removeClass('is-invalid');
        $form.find('[data-error]').removeClass('d-block').text('');
        $form.find('[data-form-error]').addClass('d-none');

        $.ajax({ url: $form.attr('action'), method: 'POST', data: new FormData(this), processData: false, contentType: false })
            .done(result => {
                if ($form.is('[data-import]')) showImport($form, result);
                else if (result.ok) { modal.hide(); toast(result.message); load(); }
                else showErrors($form, result);
            })
            .fail(failed)
            .always(() => $button.prop('disabled', false));
    });

    $(document).on('click', '[data-delete]', function () {
        deleteUrl = $(this).data('delete');
        $('#confirmName').text($(this).data('name'));
        confirmModal.show();
    });

    $('#confirmOk').on('click', function () {
        const $button = $(this).prop('disabled', true);
        $.post(deleteUrl, $('#antiforgery input').serialize())
            .done(result => { toast(result.message, result.ok ? 'success' : 'danger'); load(); })
            .fail(failed)
            .always(() => { $button.prop('disabled', false); confirmModal.hide(); });
    });

    load();
});
