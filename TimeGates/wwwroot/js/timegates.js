// Turns the minutes typed on the TimeGates page into readable text ("90" -> "1 hour 30 mins") on every keystroke.
// Markup: [data-tg-row] holds an <input> and a [data-tg-readable]. [data-tg-minutes="90"] is a fixed value.

const plural = (value, unit) => `${value} ${unit}${value === 1 ? "" : "s"}`;

export function describe(minutes) {
    const total = Math.round(minutes * 60);
    if (total <= 0) {
        return "No wait";
    }

    return [
        [Math.floor(total / 86400), "day"],
        [Math.floor(total / 3600) % 24, "hour"],
        [Math.floor(total / 60) % 60, "min"],
        [total % 60, "sec"],
    ]
        .filter(([value]) => value > 0)
        .map(([value, unit]) => plural(value, unit))
        .join(" ");
}

function updateRow(row) {
    const input = row.querySelector("input");
    const output = row.querySelector("[data-tg-readable]");
    if (!input || !output) {
        return;
    }

    const text = input.value.trim().replace(",", ".");
    const minutes = Number(text);
    const valid = text !== "" && Number.isFinite(minutes) && minutes >= 0;
    output.textContent = valid ? describe(Math.min(minutes, Number(row.dataset.tgMax))) : "Enter a number of minutes";
}

export function refresh(root) {
    root?.querySelectorAll("[data-tg-row]").forEach(updateRow);
    root?.querySelectorAll("[data-tg-minutes]").forEach(el => {
        el.textContent = describe(Number(el.dataset.tgMinutes));
    });
}

export function attach(root) {
    // "click" covers the up/down arrows, which change the value without an input event
    for (const type of ["input", "change", "click", "keyup"]) {
        root.addEventListener(type, event => {
            const row = event.target.closest?.("[data-tg-row]");
            if (row) {
                updateRow(row);
            }
        });
    }

    refresh(root);
}
