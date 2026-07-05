namespace Docfx.RoslynHighlight.Core;

public static class ThemeStylesheet
{
    public static string Create(HighlightTheme theme) =>
        theme switch
        {
            HighlightTheme.Light => BaseStyles + LightVariables,
            HighlightTheme.Dark => BaseStyles + DarkVariables,
            _ => BaseStyles + LightVariables + AutoDarkVariables
        };

    const string BaseStyles = """
        pre code.rh-code {
          display: block;
          overflow-x: auto;
          padding: 1em;
        }
        code.rh-code {
          background: var(--rh-background);
          color: var(--rh-foreground);
        }
        code.rh-code .rh-keyword { color: var(--rh-keyword); }
        code.rh-code .rh-string { color: var(--rh-string); }
        code.rh-code .rh-number { color: var(--rh-number); }
        code.rh-code .rh-comment { color: var(--rh-comment); font-style: italic; }
        code.rh-code .rh-operator,
        code.rh-code .rh-punctuation { color: var(--rh-punctuation); }
        code.rh-code .rh-class-name,
        code.rh-code .rh-struct-name,
        code.rh-code .rh-interface-name,
        code.rh-code .rh-enum-name,
        code.rh-code .rh-delegate-name,
        code.rh-code .rh-type-name { color: var(--rh-type); }
        code.rh-code .rh-interface-name { color: var(--rh-interface); }
        code.rh-code .rh-enum-name { color: var(--rh-enum); }
        code.rh-code .rh-method-name,
        code.rh-code .rh-extension-method-name { color: var(--rh-method); }
        code.rh-code .rh-property-name,
        code.rh-code .rh-field-name,
        code.rh-code .rh-event-name { color: var(--rh-member); }
        code.rh-code .rh-local-name,
        code.rh-code .rh-parameter-name { color: var(--rh-local); }
        code.rh-code .rh-namespace-name { color: var(--rh-namespace); }
        code.rh-code a.rh-symbol {
          color: inherit;
          text-decoration: none;
        }
        code.rh-code a.rh-symbol:hover,
        code.rh-code a.rh-symbol:focus {
          text-decoration: underline;
        }
        code.rh-code a.rh-symbol.rh-keyword { color: var(--rh-keyword); }
        code.rh-code a.rh-symbol.rh-string { color: var(--rh-string); }
        code.rh-code a.rh-symbol.rh-number { color: var(--rh-number); }
        code.rh-code a.rh-symbol.rh-comment { color: var(--rh-comment); }
        code.rh-code a.rh-symbol.rh-operator,
        code.rh-code a.rh-symbol.rh-punctuation { color: var(--rh-punctuation); }
        code.rh-code a.rh-symbol.rh-class-name,
        code.rh-code a.rh-symbol.rh-struct-name,
        code.rh-code a.rh-symbol.rh-interface-name,
        code.rh-code a.rh-symbol.rh-enum-name,
        code.rh-code a.rh-symbol.rh-delegate-name,
        code.rh-code a.rh-symbol.rh-type-name { color: var(--rh-type); }
        code.rh-code a.rh-symbol.rh-interface-name { color: var(--rh-interface); }
        code.rh-code a.rh-symbol.rh-enum-name { color: var(--rh-enum); }
        code.rh-code a.rh-symbol.rh-method-name,
        code.rh-code a.rh-symbol.rh-extension-method-name { color: var(--rh-method); }
        code.rh-code a.rh-symbol.rh-property-name,
        code.rh-code a.rh-symbol.rh-field-name,
        code.rh-code a.rh-symbol.rh-event-name { color: var(--rh-member); }
        code.rh-code a.rh-symbol.rh-local-name,
        code.rh-code a.rh-symbol.rh-parameter-name { color: var(--rh-local); }
        code.rh-code a.rh-symbol.rh-namespace-name { color: var(--rh-namespace); }

        """;

    const string LightVariables = """
        :root {
          --rh-background: #f5f5f5;
          --rh-foreground: #000000;
          --rh-keyword: #0000ff;
          --rh-string: #a31515;
          --rh-number: #098658;
          --rh-comment: #008000;
          --rh-punctuation: #1f2328;
          --rh-type: #267f99;
          --rh-interface: #2b91af;
          --rh-enum: #2b91af;
          --rh-method: #795e26;
          --rh-member: #001080;
          --rh-local: #1f2328;
          --rh-namespace: #267f99;
        }

        """;

    const string DarkVariables = """
        :root {
          --rh-background: #1e1e1e;
          --rh-foreground: #dcdcdc;
          --rh-keyword: #569cd6;
          --rh-string: #ce9178;
          --rh-number: #b5cea8;
          --rh-comment: #6a9955;
          --rh-punctuation: #d4d4d4;
          --rh-type: #4ec9b0;
          --rh-interface: #b8d7a3;
          --rh-enum: #b8d7a3;
          --rh-method: #dcdcaa;
          --rh-member: #9cdcfe;
          --rh-local: #d4d4d4;
          --rh-namespace: #4ec9b0;
        }

        """;

    const string AutoDarkVariables = """
        [data-bs-theme="dark"] {
          --rh-background: #1e1e1e;
          --rh-foreground: #dcdcdc;
          --rh-keyword: #569cd6;
          --rh-string: #ce9178;
          --rh-number: #b5cea8;
          --rh-comment: #6a9955;
          --rh-punctuation: #d4d4d4;
          --rh-type: #4ec9b0;
          --rh-interface: #b8d7a3;
          --rh-enum: #b8d7a3;
          --rh-method: #dcdcaa;
          --rh-member: #9cdcfe;
          --rh-local: #d4d4d4;
          --rh-namespace: #4ec9b0;
        }
        @media (prefers-color-scheme: dark) {
          :root:not([data-bs-theme="light"]) {
            --rh-background: #1e1e1e;
            --rh-foreground: #dcdcdc;
            --rh-keyword: #569cd6;
            --rh-string: #ce9178;
            --rh-number: #b5cea8;
            --rh-comment: #6a9955;
            --rh-punctuation: #d4d4d4;
            --rh-type: #4ec9b0;
            --rh-interface: #b8d7a3;
            --rh-enum: #b8d7a3;
            --rh-method: #dcdcaa;
            --rh-member: #9cdcfe;
            --rh-local: #d4d4d4;
            --rh-namespace: #4ec9b0;
          }
        }

        """;
}
