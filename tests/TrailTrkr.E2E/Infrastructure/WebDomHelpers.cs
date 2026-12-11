using System.Diagnostics;
using OpenQA.Selenium;
using OpenQA.Selenium.Appium;
using OpenQA.Selenium.Support.UI;
using Xunit.Abstractions;

namespace TrailTrkr.E2E.Infrastructure;

public sealed class WebDomHelpers
{
    private readonly AppiumDriver _driver;

    public WebDomHelpers(AppiumDriver driver)
    {
        _driver = driver;
    }

    public static By ByTestId(string testId) =>
        By.CssSelector($"[data-testid='{testId}']");

    public IWebElement WaitVisible(By locator, TimeSpan? timeout = null)
    {
        var wait = new WebDriverWait(_driver, timeout ?? TimeSpan.FromSeconds(15));
        wait.IgnoreExceptionTypes(typeof(NoSuchElementException), typeof(StaleElementReferenceException));
        return wait.Until(d =>
        {
            var els = d.FindElements(locator);
            var visible = els.FirstOrDefault(e => e.Displayed);
            return visible;
        }) ?? throw new WebDriverTimeoutException($"Element not visible: {locator}");
    }

    public void WaitHidden(By locator, TimeSpan? timeout = null)
    {
        var wait = new WebDriverWait(_driver, timeout ?? TimeSpan.FromSeconds(15));
        wait.IgnoreExceptionTypes(typeof(NoSuchElementException), typeof(StaleElementReferenceException));
        wait.Until(d =>
        {
            var els = d.FindElements(locator);
            return els.Count == 0 || els.All(e => !e.Displayed);
        });
    }

    public bool IsVisibleNow(By locator, TimeSpan? timeout = null)
    {
        try
        {
            WaitVisible(locator, timeout ?? TimeSpan.FromSeconds(2));
            return true;
        }
        catch
        {
            return false;
        }
    }

    public IWebElement WaitTextVisible(string textSubstring, TimeSpan? timeout = null)
    {
        var wait = new WebDriverWait(_driver, timeout ?? TimeSpan.FromSeconds(15));
        wait.IgnoreExceptionTypes(typeof(NoSuchElementException), typeof(StaleElementReferenceException));
        return wait.Until(d =>
        {
            var body = d.FindElement(By.TagName("body"));
            return body.Text.Contains(textSubstring, StringComparison.OrdinalIgnoreCase) ? body : null;
        }) ?? throw new WebDriverTimeoutException($"Text not found in page: {textSubstring}");
    }

    public IWebElement WaitContainsText(By locator, string textSubstring, TimeSpan? timeout = null)
    {
        var wait = new WebDriverWait(_driver, timeout ?? TimeSpan.FromSeconds(15));
        wait.IgnoreExceptionTypes(typeof(NoSuchElementException), typeof(StaleElementReferenceException));
        return wait.Until(d =>
        {
            var el = d.FindElements(locator).FirstOrDefault(e => e.Displayed);
            return el is not null && el.Text.Contains(textSubstring, StringComparison.OrdinalIgnoreCase)
                ? el
                : null;
        }) ?? throw new WebDriverTimeoutException($"Text '{textSubstring}' not found inside {locator}");
    }

    public void ClickMatchingText(By locator, TimeSpan? timeout = null, params string[] preferredTerms)
    {
        WaitVisible(locator, timeout);
        var elements = _driver.FindElements(locator).Where(e => e.Displayed).ToList();
        var match = preferredTerms.Length == 0
            ? elements.FirstOrDefault()
            : elements.FirstOrDefault(e => preferredTerms.Any(term =>
                e.Text.Contains(term, StringComparison.OrdinalIgnoreCase)));
        var target = match ?? elements.FirstOrDefault()
            ?? throw new NoSuchElementException($"No displayed element matched {locator}");

        ((IJavaScriptExecutor)_driver).ExecuteScript(
            "arguments[0].scrollIntoView({block:'center', inline:'center'});", target);
        try
        {
            target.Click();
        }
        catch (Exception)
        {
            ((IJavaScriptExecutor)_driver).ExecuteScript("arguments[0].click();", target);
        }
    }

    public void Click(By locator, TimeSpan? timeout = null)
    {
        var el = WaitVisible(locator, timeout);
        ((IJavaScriptExecutor)_driver).ExecuteScript(
            "arguments[0].scrollIntoView({block:'center', inline:'center'});", el);
        try
        {
            el.Click();
        }
        catch (Exception)
        {
            ((IJavaScriptExecutor)_driver).ExecuteScript("arguments[0].click();", el);
        }
    }

    public void Fill(By locator, string value, TimeSpan? timeout = null)
    {
        var el = WaitVisible(locator, timeout);
        ((IJavaScriptExecutor)_driver).ExecuteScript(
            "arguments[0].scrollIntoView({block:'center', inline:'center'});", el);
        // Set value + fire input and change events directly so Blazor @bind updates instantaneously
        // without opening/dismissing the mobile software keyboard.
        ((IJavaScriptExecutor)_driver).ExecuteScript("""
            const el = arguments[0];
            const val = arguments[1];
            el.focus();
            const proto = el.tagName === 'TEXTAREA'
                ? window.HTMLTextAreaElement.prototype
                : window.HTMLInputElement.prototype;
            const setter = Object.getOwnPropertyDescriptor(proto, 'value')?.set;
            if (setter) setter.call(el, val);
            else el.value = val;
            el.dispatchEvent(new Event('input', { bubbles: true }));
            el.dispatchEvent(new Event('change', { bubbles: true }));
            el.blur();
            """, el, value);
    }

    public void SetCheckbox(By locator, bool checkedState, TimeSpan? timeout = null)
    {
        var el = WaitVisible(locator, timeout);
        if (el.Selected != checkedState)
        {
            Click(locator, timeout);
        }
    }

    public void SelectOptionByValue(By selectLocator, string value, TimeSpan? timeout = null)
    {
        var el = WaitVisible(selectLocator, timeout);
        ((IJavaScriptExecutor)_driver).ExecuteScript("""
            const sel = arguments[0];
            const val = arguments[1];
            const opt = Array.from(sel.options).find(o => o.value === val);
            if (!opt) throw new Error('Option value not found: ' + val);
            sel.value = opt.value;
            sel.dispatchEvent(new Event('input', { bubbles: true }));
            sel.dispatchEvent(new Event('change', { bubbles: true }));
            """, el, value);
    }

    public string SelectFirstOptionWithPrefix(By selectLocator, string valuePrefix, TimeSpan? timeout = null)
    {
        var el = WaitVisible(selectLocator, timeout);
        var selected = ((IJavaScriptExecutor)_driver).ExecuteScript("""
            const sel = arguments[0];
            const prefix = arguments[1];
            const opt = Array.from(sel.options).find(o => o.value.startsWith(prefix));
            if (!opt) throw new Error('No option starting with: ' + prefix);
            sel.value = opt.value;
            sel.dispatchEvent(new Event('input', { bubbles: true }));
            sel.dispatchEvent(new Event('change', { bubbles: true }));
            return opt.textContent || opt.value;
            """, el, valuePrefix);
        return selected?.ToString()?.Trim() ?? string.Empty;
    }

    public void ClickMapCanvasAtFraction(By containerLocator, double fx, double fy)
    {
        var container = WaitVisible(containerLocator, TimeSpan.FromSeconds(15));
        ((IJavaScriptExecutor)_driver).ExecuteScript("""
            const root = arguments[0];
            const fx = arguments[1];
            const fy = arguments[2];
            const target = root.querySelector('canvas.mapboxgl-canvas') || root;
            const rect = target.getBoundingClientRect();
            if (rect.width <= 0 || rect.height <= 0) {
                throw new Error('Map canvas has zero dimensions');
            }
            const clientX = rect.left + rect.width * fx;
            const clientY = rect.top + rect.height * fy;
            for (const type of ['mousedown', 'mouseup', 'click']) {
                target.dispatchEvent(new MouseEvent(type, {
                    bubbles: true,
                    cancelable: true,
                    view: window,
                    clientX,
                    clientY,
                    button: 0,
                    buttons: type === 'mousedown' ? 1 : 0
                }));
            }
            """, container, fx, fy);
    }

    public static async Task<T> MeasureForNfrAsync<T>(
        ITestOutputHelper output,
        string tcId,
        string nfrId,
        long thresholdMs,
        Func<Task<T>> action)
    {
        var sw = Stopwatch.StartNew();
        var result = await action();
        sw.Stop();
        var met = sw.ElapsedMilliseconds <= thresholdMs;
        output.WriteLine($"[METRIC] {tcId} ({nfrId}): {sw.ElapsedMilliseconds}ms (threshold <= {thresholdMs}ms, met={met})");
        return result;
    }

    public static void MeasureForNfr(
        ITestOutputHelper output,
        string tcId,
        string nfrId,
        long thresholdMs,
        Action action)
    {
        var sw = Stopwatch.StartNew();
        action();
        sw.Stop();
        var met = sw.ElapsedMilliseconds <= thresholdMs;
        output.WriteLine($"[METRIC] {tcId} ({nfrId}): {sw.ElapsedMilliseconds}ms (threshold <= {thresholdMs}ms, met={met})");
    }
}
