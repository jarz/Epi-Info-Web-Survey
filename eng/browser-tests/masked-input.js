'use strict';

// jquery.maskedinput moves the caret to the first mask slot in a setTimeout after focus. Keys sent before that
// callback runs land past the last slot and are discarded, so type only once the caret is placed, as a person would,
// and report the input state if the plugin never places it.
async function clickMaskedInput(page, selector) {
    await page.locator(selector).click();
    try {
        await page.waitForFunction(target => {
            const input = document.querySelector(target);
            return input === document.activeElement && input.selectionStart === 0 && input.selectionEnd === 0;
        }, selector, { polling: 50, timeout: 5000 });
    } catch (error) {
        const state = await page.evaluate(target => {
            const input = document.querySelector(target);
            return {
                focused: input === document.activeElement,
                selectionStart: input.selectionStart,
                selectionEnd: input.selectionEnd,
                value: input.value,
                visibilityState: document.visibilityState,
                documentHasFocus: document.hasFocus()
            };
        }, selector);
        throw new Error(`Masked input ${selector} never placed its caret at the first slot: ${JSON.stringify(state)}`,
            { cause: error });
    }
}

module.exports = { clickMaskedInput };
