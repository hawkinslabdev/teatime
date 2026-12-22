# Contributing to Teatime

First off, thanks for taking the time to contribute! Please submit a PR with your suggested changes.

#### Building

Requires the [.NET 11 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/11.0).

```bash
git clone https://github.com/hawkinslabdev/teatime.git
cd teatime/Teatime
dotnet restore
dotnet watch --project src/Teatime
```

Browse to `http://localhost:5000` to visit the site.

#### Reviewing content changes

Beware that `content/extensions.json` and `head` in `content/config.json` can run script on every page. Review a pull request that touches either one as code, not as content.
