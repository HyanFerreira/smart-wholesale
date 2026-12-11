using SmartWholesale;

var passed = 0;
void Check(string name, Action test)
{
    test();
    Console.WriteLine("PASS " + name);
    passed++;
}
void Equal<T>(T expected, T actual) where T : IEquatable<T>
{
    if (!expected.Equals(actual)) throw new Exception($"Expected {expected}, got {actual}");
}
CartSnapshot Snapshot(params (int Id, int Count)[] entries)
{
    var result = new CartSnapshot();
    foreach (var entry in entries) result.Add(entry.Id, entry.Count);
    result.Complete();
    return result;
}
Check("all dictionary pairs and repeated records aggregate by ID", () =>
{
    var snapshot = Snapshot((7, 2), (3, 4), (7, 5), (9, 1));
    Equal(3, snapshot.Rows.Count);
    Equal(12L, snapshot.Total);
    Equal(3, snapshot.Rows[0].ProductId);
    Equal(7, snapshot.Rows[1].ProductId);
    Equal(7L, snapshot.Rows[1].Boxes);
});
Check("distinct IDs remain separate regardless of product names", () =>
{
    Equal(2, Snapshot((10, 2), (11, 2)).Rows.Count);
});
Check("nonpositive counts do not become visible boxes", () =>
{
    var snapshot = Snapshot((1, 0), (2, -4), (3, 2));
    Equal(1, snapshot.Rows.Count);
    Equal(2L, snapshot.Total);
});
Check("large counts cannot wrap Int32", () =>
{
    Equal(4294967294L, Snapshot((1, int.MaxValue), (1, int.MaxValue)).Total);
});
Check("native order differences alone do not redraw", () =>
{
    Equal(true, Snapshot((2, 3), (1, 2)).SameAs(Snapshot((1, 2), (2, 3))));
});
Check("removal and count changes invalidate snapshot", () =>
{
    Equal(false, Snapshot((1, 2), (2, 3)).SameAs(Snapshot((1, 2))));
    Equal(false, Snapshot((1, 2)).SameAs(Snapshot((1, 3))));
});
Check("reset clears stale products between reads", () =>
{
    var snapshot = Snapshot((1, 8));
    snapshot.Reset();
    snapshot.Add(2, 1);
    snapshot.Complete();
    Equal(1, snapshot.Rows.Count);
    Equal(2, snapshot.Rows[0].ProductId);
    Equal(1L, snapshot.Total);
});
Check("empty cart, menus and failed reads remain hidden", () =>
{
    Equal(false, HudVisibility.ShouldShow(true, true, 0, true));
    Equal(false, HudVisibility.ShouldShow(true, false, 3, true));
    Equal(false, HudVisibility.ShouldShow(true, true, 3, false));
    Equal(true, HudVisibility.ShouldShow(true, true, 3, true));
});
Check("manual hide is respected as cart changes", () =>
{
    Equal(false, HudVisibility.ShouldShow(false, true, 3, true));
    Equal(false, HudVisibility.ShouldShow(false, true, 8, true));
});
Check("held item hides HUD and release restores visibility", () =>
{
    Equal(false, HudVisibility.ShouldShow(true, true, 3, true, hasBlockingUi: false, isHoldingItem: true));
    Equal(true, HudVisibility.ShouldShow(true, true, 3, true, hasBlockingUi: false, isHoldingItem: false));
});
Check("blocking panel hides HUD even with locked cursor gameplay", () =>
{
    Equal(false, HudVisibility.ShouldShow(true, true, 3, true, hasBlockingUi: true));
    Equal(true, HudVisibility.ShouldShow(true, true, 3, true, hasBlockingUi: false));
});
Check("context transitions never override manual hide", () =>
{
    Equal(false, HudVisibility.ShouldShow(false, true, 3, true, hasBlockingUi: true, isHoldingItem: true));
    Equal(false, HudVisibility.ShouldShow(false, true, 3, true, hasBlockingUi: false, isHoldingItem: false));
});
Check("all visibility preconditions must hold independently", () =>
{
    for (int state = 0; state < 64; state++)
    {
        bool enabled = (state & 1) != 0;
        bool gameplay = (state & 2) != 0;
        bool items = (state & 4) != 0;
        bool read = (state & 8) != 0;
        bool blocked = (state & 16) != 0;
        bool held = (state & 32) != 0;
        Equal(state == 15, HudVisibility.ShouldShow(enabled, gameplay, items ? 3 : 0, read, blocked, held));
    }
});
Check("long lists fit common resolutions and both scale extremes", () =>
{
    foreach (var (width, height) in new[] { (1280, 720), (1920, 1080), (2560, 1080), (3840, 2160) })
    foreach (float scale in new[] { 0.65f, 1f, 1.5f })
    {
        var layout = HudLayout.Calculate(width, height, scale, 100);
        if (layout.VisibleRows < 1 || layout.PanelHeight * layout.Scale > height * 0.57f)
            throw new Exception("Panel exceeds height budget");
        if ((HudLayout.Width + 36) * layout.Scale > width)
            throw new Exception("Panel exceeds screen width");
    }
});
Check("short list height follows product count", () =>
{
    Equal(1, HudLayout.Calculate(1920, 1080, 1, 1).VisibleRows);
    Equal(true, HudLayout.Calculate(1920, 1080, 1, 1).PanelHeight < HudLayout.Calculate(1920, 1080, 1, 5).PanelHeight);
});
Check("native fallback remains pending until localization is ready", () =>
{
    var pending = ProductLabel.Resolve(7, null, "Raw product", true);
    Equal("Raw product", pending.Text);
    Equal(false, pending.IsLocalized);
    var ready = ProductLabel.Resolve(7, "Produto localizado", "Raw product", true);
    Equal("Produto localizado", ready.Text);
    Equal(true, ready.IsLocalized);
});
Check("missing product labels use ID and never stale names", () =>
{
    Equal("Produto #19", ProductLabel.Resolve(19, " ", null, true).Text);
    Equal("Product #20", ProductLabel.Resolve(20, null, null, false).Text);
});
WarehouseAudit Audit(params (int Id, int Count)[] cart)
{
    var result = new WarehouseAudit();
    result.Reset(Snapshot(cart));
    return result;
}
Check("empty assigned slot contributes capacity with no stored boxes", () =>
{
    var audit = Audit((7, 1));
    audit.AddSlot(101, 7, 0, 4, Array.Empty<WarehouseAudit.StoredBox>());
    Equal(0L, audit.Get(7).Boxes);
    Equal(4L, audit.Get(7).Capacity);
    Equal(1, audit.Get(7).AssignedSlots);
    Equal(true, audit.Get(7).IsConsistent);
});
Check("physical boxes count once independent of fill or weight", () =>
{
    var audit = Audit((7, 1));
    audit.AddSlot(101, 7, 2, 4, new[] { new WarehouseAudit.StoredBox(201, 1, 7), new WarehouseAudit.StoredBox(202, 2, 7) });
    Equal(2L, audit.Get(7).Boxes);
    Equal(4L, audit.Get(7).Capacity);
});
Check("repeated slot references never duplicate stock or capacity", () =>
{
    var audit = Audit((7, 1));
    var boxes = new[] { new WarehouseAudit.StoredBox(201, 1, 7) };
    audit.AddSlot(101, 7, 1, 4, boxes);
    audit.AddSlot(101, 7, 1, 4, boxes);
    Equal(1L, audit.Get(7).Boxes);
    Equal(4L, audit.Get(7).Capacity);
});
Check("box pointer and positive UID both deduplicate physical records", () =>
{
    var audit = Audit((7, 1));
    audit.AddSlot(101, 7, 1, 4, new[] { new WarehouseAudit.StoredBox(201, 1, 7) });
    audit.AddSlot(102, 7, 2, 4, new[] { new WarehouseAudit.StoredBox(201, 1, 7), new WarehouseAudit.StoredBox(999, 1, 7) });
    Equal(1L, audit.Get(7).Boxes);
    Equal(8L, audit.Get(7).Capacity);
});
Check("unlabelled stock is visible to the audit without assigned capacity", () =>
{
    var audit = Audit((7, 1));
    audit.AddSlot(101, null, 1, null, new[] { new WarehouseAudit.StoredBox(201, 1, 7) });
    Equal(1L, audit.Get(7).Boxes);
    Equal(1L, audit.Get(7).UnlabelledBoxes);
    Equal(0, audit.Get(7).AssignedSlots);
    Equal(0L, audit.Get(7).Capacity);
});
Check("multiple assignments sum capacity and do not clamp excess stock", () =>
{
    var audit = Audit((7, 1));
    audit.AddSlot(101, 7, 1, 1, new[] { new WarehouseAudit.StoredBox(201, 1, 7) });
    audit.AddSlot(102, 7, 1, 0, new[] { new WarehouseAudit.StoredBox(202, 2, 7) });
    Equal(2L, audit.Get(7).Boxes);
    Equal(1L, audit.Get(7).Capacity);
    Equal(2, audit.Get(7).AssignedSlots);
});
Check("warehouse products cannot add items to the cart projection", () =>
{
    var audit = Audit((7, 1));
    audit.AddSlot(101, 8, 1, 4, new[] { new WarehouseAudit.StoredBox(201, 1, 8) });
    Equal(false, audit.Contains(8));
    Equal(0L, audit.Get(7).Boxes);
    Equal(0L, audit.Get(7).Capacity);
});
Check("count mismatch and unreadable capacity remain inconsistent", () =>
{
    var audit = Audit((7, 1));
    audit.AddSlot(101, 7, 2, null, new[] { new WarehouseAudit.StoredBox(201, 1, 7) });
    Equal(false, audit.Get(7).IsConsistent);
    Equal(1L, audit.Get(7).Boxes);
});
Check("reassignment and reset do not retain prior capacity", () =>
{
    var audit = Audit((7, 1), (8, 1));
    audit.AddSlot(101, 7, 0, 4, Array.Empty<WarehouseAudit.StoredBox>());
    audit.Reset(Snapshot((7, 1), (8, 1)));
    audit.AddSlot(101, 8, 0, 6, Array.Empty<WarehouseAudit.StoredBox>());
    Equal(0L, audit.Get(7).Capacity);
    Equal(6L, audit.Get(8).Capacity);
});
Check("missing UID and conflicting labels are not silently verified", () =>
{
    var audit = Audit((7, 1), (8, 1));
    audit.AddSlot(101, 8, 1, 4, new[] { new WarehouseAudit.StoredBox(201, 0, 7) });
    Equal(false, audit.Get(7).IsConsistent);
    Equal(false, audit.Get(8).IsConsistent);
});
Check("conflicting pointers flag ambiguity without consuming a new UID", () =>
{
    var audit = Audit((7, 1));
    audit.AddSlot(101, 7, 3, 4, new[] {
        new WarehouseAudit.StoredBox(201, 1, 7), new WarehouseAudit.StoredBox(201, 2, 7),
        new WarehouseAudit.StoredBox(202, 2, 7) });
    Equal(2L, audit.Get(7).Boxes);
    Equal(false, audit.Get(7).IsConsistent);
});
Check("one UID cannot silently identify boxes of different products", () =>
{
    var audit = Audit((7, 1), (8, 1));
    audit.AddSlot(101, null, 2, null, new[] {
        new WarehouseAudit.StoredBox(201, 1, 7), new WarehouseAudit.StoredBox(202, 1, 8) });
    Equal(false, audit.Get(7).IsConsistent);
    Equal(false, audit.Get(8).IsConsistent);
});
Check("null box list preserves known assignment but never becomes a valid zero", () =>
{
    var audit = Audit((7, 1));
    audit.AddSlot(101, 7, null, 4, null);
    Equal(1, audit.Get(7).AssignedSlots);
    Equal(4L, audit.Get(7).Capacity);
    Equal(false, audit.Get(7).IsConsistent);
});
Check("confirmed tomato fixture and another product use physical UIDs, not contents", () =>
{
    foreach (int id in new[] { 187, 712 })
    {
        var audit = Audit((id, 1));
        var contents = new[] { (36, 42), (37, 42), (38, 42), (39, 42), (40, 42), (41, 42), (42, 39) };
        var boxes = contents.Select(x => new WarehouseAudit.StoredBox(1000 + x.Item1, x.Item1, id)).ToArray();
        audit.AddSlot(101, id, 4, 4, boxes.Take(4).ToArray());
        audit.AddSlot(102, id, 3, 4, boxes.Skip(4).ToArray());
        Equal(291, contents.Sum(x => x.Item2));
        Equal("(7/8)", WarehouseStock.From(audit.Get(id)).Text);
    }
});
Check("different capacities and empty labelled positions sum independently", () =>
{
    var audit = Audit((7, 1));
    audit.AddSlot(101, 7, 0, 4, Array.Empty<WarehouseAudit.StoredBox>());
    audit.AddSlot(102, 7, 0, 6, Array.Empty<WarehouseAudit.StoredBox>());
    Equal("(0/10)", WarehouseStock.From(audit.Get(7)).Text);
    Equal(true, WarehouseStock.From(audit.Get(7)).IsEmpty);
});
Check("no assignment differs from a labelled zero capacity", () =>
{
    var audit = Audit((7, 1));
    Equal("—", WarehouseStock.From(audit.Get(7)).Text);
    audit.AddSlot(101, 7, 0, 0, Array.Empty<WarehouseAudit.StoredBox>());
    Equal("(0/0)", WarehouseStock.From(audit.Get(7)).Text);
});
Check("ordinary and weighted physical boxes publish; unsupported bakery does not", () =>
{
    var audit = Audit((7, 1));
    audit.AddSlot(101, 7, 1, 4, new[] { new WarehouseAudit.StoredBox(201, 1, 7) });
    Equal("(1/4)", WarehouseStock.From(audit.Get(7)).Text);
    audit.Mark(7, WarehouseAudit.Problem.UnsupportedCategory);
    Equal("—", WarehouseStock.From(audit.Get(7)).Text);
});
Check("duplicate UID even for same product invalidates publication", () =>
{
    var audit = Audit((7, 1));
    audit.AddSlot(101, 7, 2, 4, new[] { new WarehouseAudit.StoredBox(201, 1, 7), new WarehouseAudit.StoredBox(202, 1, 7) });
    Equal("—", WarehouseStock.From(audit.Get(7)).Text);
});
Check("unlabelled boxes never publish a presumed complete total", () =>
{
    var audit = Audit((7, 1));
    audit.AddSlot(101, 7, 0, 4, Array.Empty<WarehouseAudit.StoredBox>());
    audit.AddSlot(102, null, 1, null, new[] { new WarehouseAudit.StoredBox(201, 1, 7) });
    Equal("—", WarehouseStock.From(audit.Get(7)).Text);
});
Check("null records fail only known affected assignment", () =>
{
    var audit = Audit((7, 1), (8, 1));
    audit.AddSlot(101, 7, null, 4, null);
    audit.AddSlot(102, 8, 0, 4, Array.Empty<WarehouseAudit.StoredBox>());
    Equal("—", WarehouseStock.From(audit.Get(7)).Text);
    Equal("(0/4)", WarehouseStock.From(audit.Get(8)).Text);
});
Check("excess stock is shown without clamping", () =>
{
    var audit = Audit((7, 1));
    audit.AddSlot(101, 7, 2, 1, new[] { new WarehouseAudit.StoredBox(201, 1, 7), new WarehouseAudit.StoredBox(202, 2, 7) });
    Equal("(2/1)", WarehouseStock.From(audit.Get(7)).Text);
});
Check("immutable published stock changes on stock updates and reset never carries old values", () =>
{
    var audit = Audit((7, 1));
    audit.AddSlot(101, 7, 0, 4, Array.Empty<WarehouseAudit.StoredBox>());
    var previous = WarehouseStock.From(audit.Get(7));
    audit.Reset(Snapshot((7, 1)));
    audit.AddSlot(101, 7, 1, 4, new[] { new WarehouseAudit.StoredBox(201, 1, 7) });
    Equal("(0/4)", previous.Text);
    Equal("(1/4)", WarehouseStock.From(audit.Get(7)).Text);
    audit.Reset(Snapshot((8, 1)));
    Equal(false, audit.Contains(7));
    Equal("—", WarehouseStock.From(audit.Get(8)).Text);
    audit.MarkIncomplete();
    Equal("—", WarehouseStock.From(audit.Get(8)).Text);
});
Check("publication rejects each incomplete source without affecting another product", () =>
{
    foreach (var problem in new[] { WarehouseAudit.Problem.CountMismatch, WarehouseAudit.Problem.CapacityUnavailable,
        WarehouseAudit.Problem.MissingBoxIdentity, WarehouseAudit.Problem.AssignmentMismatch,
        WarehouseAudit.Problem.IndexMismatch, WarehouseAudit.Problem.OutsideRack })
    {
        var audit = Audit((7, 1), (8, 1));
        audit.AddSlot(101, 7, 0, 4, Array.Empty<WarehouseAudit.StoredBox>());
        audit.AddSlot(102, 8, 0, 6, Array.Empty<WarehouseAudit.StoredBox>());
        audit.Mark(7, problem);
        Equal("—", WarehouseStock.From(audit.Get(7)).Text);
        Equal("(0/6)", WarehouseStock.From(audit.Get(8)).Text);
    }
});
Check("removed IDs cannot resurrect stale stock before next warehouse poll", () =>
{
    var audit = Audit((7, 1));
    audit.AddSlot(101, 7, 0, 4, Array.Empty<WarehouseAudit.StoredBox>());
    var cache = new WarehouseStockCache();
    cache.Set(7, WarehouseStock.From(audit.Get(7)));
    cache.Retain(Snapshot((8, 1)));
    cache.Retain(Snapshot((7, 1), (8, 1)));
    Equal("—", cache.Get(7).Text);
});
Check("stock updates with unchanged cart and failure or save reset clears published values", () =>
{
    var cart = Snapshot((7, 1));
    var audit = Audit((7, 1));
    var cache = new WarehouseStockCache();
    audit.AddSlot(101, 7, 0, 4, Array.Empty<WarehouseAudit.StoredBox>());
    cache.Set(7, WarehouseStock.From(audit.Get(7)));
    audit.Reset(cart);
    audit.AddSlot(101, 7, 1, 4, new[] { new WarehouseAudit.StoredBox(201, 1, 7) });
    cache.Retain(cart);
    cache.Set(7, WarehouseStock.From(audit.Get(7)));
    Equal("(1/4)", cache.Get(7).Text);
    cache.Clear();
    Equal("—", cache.Get(7).Text);
});
Console.WriteLine($"{passed} checks passed.");
