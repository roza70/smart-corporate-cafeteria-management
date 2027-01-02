document.querySelectorAll('input[type="password"]').forEach(function (input) {
    var btn = document.createElement('button');
    btn.type = 'button';
    btn.className = 'btn btn-sm btn-link p-0 mt-1 d-block';
    btn.textContent = 'Show password';
    btn.addEventListener('click', function () {
        var hidden = input.type === 'password';
        input.type = hidden ? 'text' : 'password';
        btn.textContent = hidden ? 'Hide password' : 'Show password';
    });
    var group = input.closest('.input-group');
    (group || input).insertAdjacentElement('afterend', btn);
});
