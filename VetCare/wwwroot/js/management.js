document.querySelectorAll("form[data-confirm]").forEach(form => {
    form.addEventListener("submit", event => {
        if (!window.confirm(form.dataset.confirm)) event.preventDefault();
    });
});
document.querySelectorAll("button[data-confirm]").forEach(button => {
    button.addEventListener("click", event => {
        if (!window.confirm(button.dataset.confirm)) event.preventDefault();
    });
});

const options = document.querySelector("#serviceOptions");
if (options) {
    const clinic = document.querySelector("#ClinicId");
    const updateServices = () => {
        let count = 0;
        options.querySelectorAll("[data-clinic]").forEach(label => {
            const visible = label.dataset.clinic === clinic.value;
            const input = label.querySelector("input");
            label.hidden = input.disabled = !visible;
            if (!visible) input.checked = false;
            else count++;
        });
        options.querySelector("small").hidden = count > 0;
    };
    clinic.addEventListener("change", updateServices);
    updateServices();
}
document.querySelectorAll(".hours [name=closed]").forEach(box => {
    const update = () => box.form.querySelectorAll("input[type=time]").forEach(input => input.disabled = box.checked);
    box.addEventListener("change", update);
    update();
});
