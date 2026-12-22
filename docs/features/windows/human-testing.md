# windows — Human Testing

**Epic:** windows
**Last Updated:** 2026-12-22 10:12

> An `/autorun-epic` run adds one section per feature, and one demo line per slice as the slice lands. Check an item after you test it.

## window-chrome

- [ ] Phase 1 demo: a person runs `dotnet run --project samples/HelloPanel/HelloPanel.csproj -- --window`, drags the window by its title bar, and sees it follow the pointer.
- [ ] Phase 2 demo: a person runs HelloPanel with `--window`, drags the window past each edge of the screen, and still sees the full height of the title bar and a part to grab.
- [ ] Phase 3 demo: a person runs HelloPanel with `--window`, clicks the close button, and sees the window go away, because the sample handles `CloseRequested`.
- [ ] Phase 4 demo: a developer runs `WindowTemplateTests` and sees that a `<ui:WindowChrome>` template with one child equals the C# tree.
