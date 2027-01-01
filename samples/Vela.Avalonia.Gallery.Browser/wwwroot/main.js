import { dotnet } from './_framework/dotnet.js';

const isBrowser = typeof window !== 'undefined';
if (!isBrowser) throw new Error('Expected to be running in a browser');

const outEl = document.getElementById('out');
const splashEl = document.getElementById('vela-splash');

/**
 * Workaround for Avalonia.Browser 12.2.x IME duplication on WebKit/Safari (and similar browsers):
 * Avalonia's input queue forwards DOM keydown events without checking isComposing/keyCode === 229,
 * and BrowserInputHandler.DispatchInput synthesizes RawTextInputEventArgs for any single-char key.
 * On macOS Safari, CJK IME composition emits keydown with key="h"/"a"/"o"/"d" and keyCode=229
 * alongside compositionupdate("hao d"), producing duplicate text ("haod" + underlined "hao d").
 * Intercepting IME keydown/keyup in the capture phase (without calling preventDefault()) preserves
 * native browser composition while preventing duplicate synthetic text input in Avalonia.
 */
function installBrowserImeGuard(hostEl) {
    if (!hostEl) return;

    let isComposing = false;

    const isAvaloniaImeInput = (target) =>
        target instanceof HTMLElement && target.classList.contains('avalonia-input-element');

    const resetComposition = () => {
        isComposing = false;
    };

    hostEl.addEventListener('compositionstart', (event) => {
        if (isAvaloniaImeInput(event.target)) {
            isComposing = true;
        }
    }, true);

    hostEl.addEventListener('compositionend', (event) => {
        if (isAvaloniaImeInput(event.target)) {
            isComposing = false;
        }
    }, true);

    hostEl.addEventListener('focusout', resetComposition, true);
    window.addEventListener('blur', resetComposition);
    document.addEventListener('visibilitychange', () => {
        if (document.visibilityState !== 'visible') {
            resetComposition();
        }
    });

    const handleKeyEvent = (event) => {
        if (!isAvaloniaImeInput(event.target)) return;

        const isExplicitImeEvent = event.isComposing || event.keyCode === 229 || event.key === 'Process';
        if (!isExplicitImeEvent) {
            if (!isComposing) return;
            // Defensive recovery: browser shortcuts (Cmd/Ctrl) after a missed compositionend
            // must not stay trapped by a stale composition flag.
            if (event.metaKey || event.ctrlKey) {
                isComposing = false;
                return;
            }
        }

        // Stop propagation to Avalonia's bubble-phase key handler without calling preventDefault(),
        // so the browser's native IME pipeline still processes the key and drives composition events.
        event.stopPropagation();
    };

    hostEl.addEventListener('keydown', handleKeyEvent, true);
    hostEl.addEventListener('keyup', handleKeyEvent, true);
}

installBrowserImeGuard(outEl);

function showSplashError(err) {
    console.error('[Vela.Avalonia] Failed to start WebAssembly Gallery:', err);
    if (!splashEl) return;
    const subEl = splashEl.querySelector('.splash-sub');
    const barEl = splashEl.querySelector('.splash-bar');
    if (barEl) barEl.remove();
    if (subEl) {
        subEl.classList.add('is-error');
        subEl.textContent = `Startup failed: ${err?.message || String(err)}`;
    }
}

try {
    const dotnetRuntime = await dotnet
        .withDiagnosticTracing(false)
        .withApplicationArgumentsFromQuery()
        .create();

    const config = dotnetRuntime.getConfig();

    // Hide the splash overlay as soon as Avalonia attaches its canvas into #out
    if (outEl && splashEl) {
        const observer = new MutationObserver(() => {
            if (outEl.querySelector('canvas')) {
                splashEl.classList.add('is-hidden');
                setTimeout(() => splashEl.remove(), 260);
                observer.disconnect();
            }
        });
        observer.observe(outEl, { childList: true, subtree: true });
    }

    await dotnetRuntime.runMain(config.mainAssemblyName, [globalThis.location.href]);
} catch (err) {
    showSplashError(err);
}
