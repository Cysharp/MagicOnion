# Website

This website is built using [Docusaurus](https://docusaurus.io/), a modern static website generator.

### Installation

Use Node.js 22.13.0 or later and pnpm 11. CI uses Node.js 26 LTS.

```
$ pnpm
```

### Local Development

```
$ pnpm start
```

This command starts a local development server and opens up a browser window. Most changes are reflected live without having to restart the server.

### Build

```
$ pnpm build
```

This command generates static content into the `build` directory and can be served using any static contents hosting service.

### Dependency maintenance

Run `pnpm audit` after updating dependencies and verify the website with `pnpm build`.

The overrides in `pnpm-workspace.yaml` select patched versions of Tinypool, Serialize JavaScript, SockJS's UUID and WebSocket driver dependencies, and Mermaid's KaTeX dependency until upstream dependency ranges include those fixes. Mermaid stays on version 11 to avoid introducing the EPL/GPL-licensed `elkjs` dependency. The Can I Use data, `graceful-fs`, and `sax` retain existing versions to avoid unrelated dependency and license changes. Review these overrides when upgrading Docusaurus.
