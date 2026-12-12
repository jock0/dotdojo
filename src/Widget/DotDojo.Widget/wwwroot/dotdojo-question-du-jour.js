/*
 * DotDojo — question of the day, variant A: loader of the Blazor custom element (WebAssembly).
 * Usage on any page:
 *   <script src="https://<dotdojo>/widget/a/dotdojo-question-du-jour.js" defer></script>
 *   <dotdojo-question-du-jour lang="fr"></dotdojo-question-du-jour>
 * The .NET runtime and the application are fetched from DotDojo, not from the host page.
 */
(() => {
  const origin = new URL(document.currentScript.src).origin;
  const base = `${origin}/widget/a/`;
  // Read by the component through JS interop: the page it runs on is not DotDojo.
  window.DotDojoWidget = { origin: () => origin };

  const styles = document.createElement("link");
  styles.rel = "stylesheet";
  styles.href = `${base}DotDojo.Widget.styles.css`;
  document.head.append(styles);

  const blazor = document.createElement("script");
  blazor.src = `${base}_framework/blazor.webassembly.js`;
  blazor.setAttribute("autostart", "false");
  // Blazor imports the library initializers from the host page's address; handing it the module already
  // imported from DotDojo avoids that lookup (the CustomElements module only defines registerBlazorCustomElement).
  const initializer = "_content/Microsoft.AspNetCore.Components.CustomElements/Microsoft.AspNetCore.Components.CustomElements.lib.module.js";
  blazor.onload = async () => {
    const moduleExports = await import(`${origin}/${initializer}`);
    await Blazor.start({
      loadBootResource: (type, name) => `${base}_framework/${name}`,
      configureRuntime: runtime => runtime.withConfig({
        resources: { libraryInitializers: [{ name: initializer, moduleExports }] }
      })
    });
  };
  document.head.append(blazor);
})();
