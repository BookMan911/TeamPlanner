window.accountMenu = {
    registerOutsideClick: function (dotNetRef) {
        document.addEventListener('click', function handler(e) {
            if (!e.target.closest('.account-menu-container')) {
                dotNetRef.invokeMethodAsync('CloseDropdown');
            }
        });
    }
};