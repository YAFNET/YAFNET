import BaseChoices, { ClassNames, Options } from 'choices.js';

// the types of the npm package, except for two options it declares too strict:
// the class names are merged with the default ones, and the templates callback is called with the instance as this
export interface ChoicesOptions extends Partial<Omit<Options, 'classNames' | 'callbackOnCreateTemplates'>> {
	classNames?: Partial<ClassNames>;
	callbackOnCreateTemplates?: ((this: Choices, template: (html: string) => any, ...args: any[]) => Record<string, any>) | null;
}

export default class Choices extends BaseChoices {
	constructor(element?: string | Element | HTMLInputElement | HTMLSelectElement, userConfig?: ChoicesOptions);
}
