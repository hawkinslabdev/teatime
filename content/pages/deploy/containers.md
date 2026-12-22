---
title: Running Teatime with Docker
description: A take on deploying Teatime as a container.
page-prev: /deploy/
page-next: /examples/
---

Teatime is built to be published as a containerized image, so it'll run anywhere Docker does. To get started, create a `docker-compose.yml`:

```yaml [docker-compose.yml]
services:
  teatime:
    image: ghcr.io/hawkinslabdev/teatime:latest
    container_name: teatime
    ports:
      - "8080:8080"
    volumes:
      - ./content:/app/content:ro,Z
```

Mount your `content/` folder so your posts stay editable from the host, then bring it up:

```bash
docker compose up -d
```

Your blog is then available at `http://localhost:8080`.

::: tip
Because `content/` is a volume, dropping in a new Markdown post is enough for it to appear. There is no process to restart since the server will pick these changes up automagically.
:::

The container runs as user `1654`, not root. That user needs read access to `content/`, and write access to any folder Teatime writes to, such as a [git-synced](/deploy/git/) `content/` or a mounted `/app/data`: `chown -R 1654:1654 data`.

Behind a reverse proxy, set `Docs:BasePath` (or `--base-path` for a static export) so every internal link resolves under your chosen path. For the one time setup, the [installation guide](/deploy/install/) covers the rest, and [environment variables](/deploy/environment/) lists what you can set from your compose file.
