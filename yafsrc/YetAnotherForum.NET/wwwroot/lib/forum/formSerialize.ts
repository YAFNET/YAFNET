/**
 * The fields of a form as the JSON body of a dialog request (the [FromBody] models of the modal controllers).
 *
 * - The fields the browser would send (FormData): no disabled fields, no buttons, unchecked radio buttons left out.
 * - Empty values are left out: the property keeps its default (an empty text would not bind to a number).
 * - A check box is a boolean (checked or not), its hidden "false" field of asp-for is ignored;
 *   several check boxes with the same name are the list of the checked values.
 * - A multiple select is always a list, several other fields with the same name are a list too.
 * - Files are not sent (an upload dialog sends its own FormData).
 * @param form The form.
 */
export function serializeForm(form: HTMLFormElement): string {
	const checkBoxes = new Map<string, HTMLInputElement[]>();
	const lists = new Set<string>();

	for (const element of Array.from(form.elements)) {
		if (element instanceof HTMLInputElement && element.type === 'checkbox' && element.name && !element.disabled) {
			checkBoxes.set(element.name, [...(checkBoxes.get(element.name) ?? []), element]);
		} else if (element instanceof HTMLSelectElement && element.multiple && element.name) {
			lists.add(element.name);
		}
	}

	const values: Record<string, unknown> = {};

	new FormData(form).forEach((value, name) => {
		if (checkBoxes.has(name) || typeof value !== 'string' || value === '') {
			return;
		}

		const existing = values[name];

		if (existing === undefined) {
			values[name] = lists.has(name) ? [value] : value;
		} else {
			values[name] = ([] as unknown[]).concat(existing, value);
		}
	});

	checkBoxes.forEach((boxes, name) => {
		values[name] = boxes.length === 1
			? boxes[0].checked
			: boxes.filter(box => box.checked).map(box => box.value);
	});

	return JSON.stringify(values);
}
