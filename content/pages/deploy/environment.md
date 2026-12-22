---
title: Environment Variables
description: Every setting Teatime reads from the environment.
page-prev: /deploy/
page-next: /examples/
---

Teatime runs fine with none of these set. They earn their keep at deployment time: the port, whether drafts show, and any key that should stay out of version control.

Environment variables win over `appsettings.json`. Each setting has a plain name such as `DOCS_PAGE_SIZE`. The .NET form with a double underscore, `Docs__PageSize`, works too and wins when both are set.

## Hosting

| Variable | Default | What it does |
| --- | --- | --- |
| `ASPNETCORE_URLS` | `http://localhost:5000` | Address and port. The Docker image sets `http://+:8080`. |
| `ASPNETCORE_ENVIRONMENT` | `Production` | `Development` shows drafts and logs more. |
| `ALLOWED_HOSTS` | `*` | Host names the server answers to, separated by `;`. |
| `PROXY_TRUSTED` | none | Comma-separated proxy IPs or CIDR networks allowed to set `X-Forwarded-For`. |
| `PROXY_TRUST_ANY` | `false` | Honours the forwarded header from any caller. |
| `ALTCHA_ENABLED` | `false` | Turns on the ALTCHA proof-of-work gate. |
| `ALTCHA_SESSION_HOURS` | `24` | Hours a solved gate stays valid. |
| `ALTCHA_KEYS_PATH` | none | Folder for the session keys. The Docker image sets `/app/data/keys`. |

Worth double checking on a live server: drafts are visible in `Development` and hidden everywhere else, including `/raw`, the API and search.

### The ALTCHA gate

The gate covers pages, not files. Everything under `/assets`, `/bookmarks`, `/icons` and `/theme` (including `theme.json`) stays readable without solving it, so keep anything private out of those folders.

Until a visitor solves it, every page answers `503` with a `Retry-After` header. Search engines cannot solve it either, so a gated blog drops out of their results.

Mount `/app/data` to keep solved sessions when the container is recreated. The folder must be writable by user `1654`.

### Behind a reverse proxy

Rate limits are counted per reader IP, and behind nginx, Caddy, or a container ingress every request arrives from the proxy instead. Left unconfigured, the sign-up budget of five per ten minutes ends up shared by everyone, and a single bot can close the form for the whole site. The ALTCHA gate has a budget too, of 60 requests a minute. Teatime also cannot tell that the reader used https, so the gate cookie goes out without its `Secure` flag.

Listing your proxy fixes it. Loopback is trusted already, so a proxy on the same host needs nothing:

```bash
PROXY_TRUSTED=10.0.0.0/8,172.18.0.5
```

`PROXY_TRUST_ANY=true` skips the list entirely, which is convenient when your ingress has no fixed address. It does mean any caller who can reach the port may claim any IP, so it suits a container that only its proxy can talk to, and little else. Teatime notes the choice in the startup log.

## Content

| Variable | Default | What it does |
| --- | --- | --- |
| `DOCS_ROOT_PATH` | `content` | Path to your content folder. |
| `DOCS_PAGE_SIZE` | `10` | Posts per page on the home feed. |
| `DOCS_ENABLE_HOT_RELOAD` | `true` | Rebuilds when a file changes. |
| `DOCS_DEFAULT_PAGE` | `index` | Filename used as a folder's own page. |
| `DOCS_BASE_PATH` | none | Subdirectory prefix, such as `/blog`. |
| `PUBLIC_BASE_URL` | none | Public origin for canonical URLs, feeds, the sitemap and `robots.txt`, such as `https://example.com`. An `https` value also turns on HSTS. Unset, the request's `Host` header is used, so set it in production. |
| `DOCS_CONTENT_SECURITY_POLICY` | built in | Replaces the default policy. |
| `DOCS_THEME` | none | Built-in theme name, overriding `config.json`. |

`DOCS_BASE_PATH` prefixes every internal link. Pass the same value to a static export with `--base-path` so the two agree.

`DOCS_THEME` suits a deployment that wants a different look than the one in version control. It outranks `theme` in `config.json`, and `--theme <name>` on the command line outranks both.

## Health checks

`GET /health` answers `200` with the current build version, page count, and uptime in seconds:

```json
{ "status": "ok", "buildVersion": 17, "pages": 42, "uptimeSeconds": 3600 }
```

It answers `503` with `"status": "empty"` when no content has been built, which is what an uptime monitor such as [Uptime Kuma](https://github.com/louislam/uptime-kuma) should watch for. The route adapts no rate limit, so polling it every few seconds is fine.

## Logs

Warnings and errors are written to `logs/teatime-<date>.log` beside the binary, rolling daily and keeping a fortnight. Everything at `Information` continues to go to the console only, which keeps the file small enough to read.

The `Serilog` section of `appsettings.json` holds the settings, so pointing `path` at a mounted volume or lowering `restrictedToMinimumLevel` are both single-line changes. Setting `Serilog__WriteTo__1__Args__path` in the environment works too.

## Secrets

No fixed names. An extension setting reading `${SOME_NAME}` looks up exactly that variable:

```json [content/extensions.json]
{
  "extensions": {
    "beacon": {
      "enabled": true,
      "url": "https://beacon.example.com",
      "bucket": "newsletter_en",
      "apiKey": "${BEACON_API_KEY}"
    }
  }
}
```

Unset means the extension stays disabled, with the reason in the startup log rather than in a reader's browser. See [Extensions](/extensions/) for the rest.

## In a container

```yaml [docker-compose.yml]
services:
  teatime:
    image: teatime
    environment:
      - ASPNETCORE_ENVIRONMENT=Production
      - DOCS_PAGE_SIZE=12
      - BEACON_API_KEY=${BEACON_API_KEY}
    volumes:
      - ./content:/app/content
```

Leaving the secret's value out, as above, lets Docker read it from your shell or a `.env` file, so it never lands in the file you commit.

::: Warning
 If a setting seems ignored, check the spelling. `DOCS_PAGESIZE` is nothing at all, `DOCS_PAGE_SIZE` is the setting you meant. In the .NET form, a single underscore does nothing: `Docs_PageSize` is ignored, `Docs__PageSize` works.
:::
