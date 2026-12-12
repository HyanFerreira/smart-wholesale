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
        if (layout.VisibleRows < 1 || layout.VisibleRows > 6 || layout.PanelHeight * layout.Scale > height * 0.57f)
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
Check("HUD displays at most six rows, including empty and exact-six lists", () =>
{
    foreach (var (count, expected) in new[] { (0, 0), (1, 1), (5, 5), (6, 6), (7, 6), (12, 6), (100, 6) })
    {
        var layout = HudLayout.Calculate(1920, 1080, 1, count);
        Equal(expected, layout.VisibleRows);
        Equal(88f + expected * 44f, layout.PanelHeight);
    }
});
Check("wheel moves one row in either direction without wrap or magnitude jumps", () =>
{
    int offset = 0;
    foreach (float wheel in new[] { -0.1f, -1f, -120f, -3f, -1f, -1f })
        offset = HudScroll.Move(offset, 12, 6, wheel);
    Equal(6, offset); // 7–12 / 12 after six downward steps
    Equal(6, HudScroll.Move(offset, 12, 6, -1));
    Equal(5, HudScroll.Move(offset, 12, 6, 120));
    for (int i = 0; i < 20; i++) offset = HudScroll.Move(offset, 12, 6, 1);
    Equal(0, offset);
    Equal(0, HudScroll.Move(offset, 12, 6, 1));
    Equal(3, HudScroll.Move(3, 12, 6, 0));
});
Check("scroll clamps after removal, empty list and viewport changes", () =>
{
    Equal(2, HudScroll.Clamp(6, 8, 6));
    Equal(0, HudScroll.Clamp(6, 6, 6));
    Equal(0, HudScroll.Clamp(6, 3, 3));
    Equal(0, HudScroll.Clamp(6, 0, 0));
    Equal(6, HudScroll.Clamp(6, 20, 6));
    Equal(3, HudScroll.Clamp(8, 9, 6));
    Equal(0, HudScroll.Clamp(-1, 12, 6));
    foreach (int count in new[] { 0, 1, 5, 6 })
        foreach (float wheel in new[] { -1f, 1f })
            Equal(0, HudScroll.Move(0, count, count, wheel));
});
Check("navigation preserves every original ID, quantity, order and total", () =>
{
    var cart = Snapshot(Enumerable.Range(1, 12).Select(id => (id, id * 3)).ToArray());
    var original = cart.Rows.Select(row => (row.ProductId, row.Boxes)).ToArray();
    long total = cart.Total;
    int offset = 0;
    for (int i = 0; i < 100; i++)
    {
        offset = HudScroll.Move(offset, cart.Rows.Count, 6, i < 50 ? -1 : 1);
        Equal(12, cart.Rows.Count);
        Equal(total, cart.Total);
        for (int row = 0; row < original.Length; row++)
        {
            Equal(original[row].ProductId, cart.Rows[row].ProductId);
            Equal(original[row].Boxes, cart.Rows[row].Boxes);
        }
    }
});
Check("scroll requires control, visible HUD and no selected native UI", () =>
{
    for (int state = 0; state < 8; state++)
        Equal(state == 3, HudVisibility.CanScroll((state & 1) != 0, (state & 2) != 0, (state & 4) != 0));
});
Check("retained inactive bag no longer means an actively held item", () =>
{
    Equal(true, HudVisibility.IsHoldingItem(false, false, false)); // unavailable remains fail safe
    Equal(false, HudVisibility.IsHoldingItem(true, false, false)); // destroyed/cleared
    Equal(false, HudVisibility.IsHoldingItem(true, true, false)); // retained inactive bag
    Equal(true, HudVisibility.IsHoldingItem(true, true, true)); // bag/box actively held
});
Check("repeated bag activation restores HUD without changing manual preference", () =>
{
    foreach (bool initiallyVisible in new[] { true, false })
    foreach (bool toggleInBag in new[] { true, false })
    {
        bool preference = initiallyVisible;
        for (int cycle = 0; cycle < 20; cycle++)
        {
            bool held = HudVisibility.IsHoldingItem(true, true, true);
            Equal(false, HudVisibility.ShouldShow(preference, true, 12, true, false, held));
            if (toggleInBag) preference = !preference; // same preference toggle used by F8
            Equal(false, HudVisibility.ShouldShow(preference, true, 12, true, false, held));
            held = HudVisibility.IsHoldingItem(true, true, false); // same native reference retained
            Equal(preference, HudVisibility.ShouldShow(preference, true, 12, true, false, held));
        }
    }
});
Check("bag closure cannot bypass another UI, scene gate or read failure", () =>
{
    bool held = HudVisibility.IsHoldingItem(true, true, false);
    Equal(false, HudVisibility.ShouldShow(true, true, 12, true, true, held));
    Equal(false, HudVisibility.ShouldShow(true, false, 12, true, false, held));
    Equal(false, HudVisibility.ShouldShow(true, true, 12, false, false, held));
    Equal(false, HudVisibility.ShouldShow(false, true, 12, true, false, held));
    Equal(true, HudVisibility.ShouldShow(true, true, 12, true, false, held));
    held = HudVisibility.IsHoldingItem(true, true, true); // recreated active object still blocks
    Equal(false, HudVisibility.ShouldShow(true, true, 12, true, false, held));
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
WarehouseStock CheckStockIndexes(WarehouseAudit audit, int id, long[]? labels, long[]? operational)
{
    audit.ValidateSlotIndex(id, labels, allowMissingEmptySlots: false);
    audit.ValidateSlotIndex(id, operational, allowMissingEmptySlots: true);
    return WarehouseStock.From(audit.Get(id));
}
Check("last-box removal preserves verified empty allocations and updates the stock cache", () =>
{
    const int product = 73;
    const long slot2 = 102;
    const long slot3 = 103;
    var cart = Snapshot((product, 1));
    var audit = new WarehouseAudit();
    var cache = new WarehouseStockCache();
    var empty = Array.Empty<WarehouseAudit.StoredBox>();
    var box = new[] { new WarehouseAudit.StoredBox(201, 184, product) };
    var labels = new[] { slot2, slot3 };

    audit.Reset(cart);
    audit.AddSlot(slot2, product, 1, 2, box);
    audit.AddSlot(slot3, product, 0, 2, empty, nativeRecordCount: 0);
    cache.Set(product, CheckStockIndexes(audit, product, labels, labels));
    Equal("(1/4)", cache.Get(product).Text);

    audit.Reset(cart);
    audit.AddSlot(slot2, product, 0, 2, empty, nativeRecordCount: 0);
    audit.AddSlot(slot3, product, 0, 2, empty, nativeRecordCount: 0);
    cache.Set(product, CheckStockIndexes(audit, product, labels, new[] { slot3 }));
    Equal("(0/4)", cache.Get(product).Text);
    Equal(true, cache.Get(product).IsEmpty);
    Equal(1L, cart.Total);
    Equal(1L, cart.Rows[0].Boxes);

    audit.Reset(cart);
    audit.AddSlot(slot2, product, 0, 2, empty, nativeRecordCount: 0);
    audit.AddSlot(slot3, product, 0, 2, empty, nativeRecordCount: 0);
    Equal("(0/4)", CheckStockIndexes(audit, product, labels, Array.Empty<long>()).Text);
});
Check("clearing an empty label removes capacity and reassigning or refilling restores the new sample", () =>
{
    const int product = 73;
    var audit = Audit((product, 1));
    var empty = Array.Empty<WarehouseAudit.StoredBox>();
    audit.AddSlot(102, null, 0, null, empty);
    audit.AddSlot(103, product, 0, 2, empty, nativeRecordCount: 0);
    Equal("(0/2)", CheckStockIndexes(audit, product, new long[] { 103 }, new long[] { 103 }).Text);

    audit.Reset(Snapshot((product, 1)));
    audit.AddSlot(102, product, 0, 2, empty, nativeRecordCount: 0);
    audit.AddSlot(103, product, 0, 2, empty, nativeRecordCount: 0);
    Equal("(0/4)", CheckStockIndexes(audit, product, new long[] { 102, 103 }, new long[] { 103 }).Text);

    audit.Reset(Snapshot((product, 1)));
    audit.AddSlot(102, product, 1, 2, new[] { new WarehouseAudit.StoredBox(201, 184, product) });
    audit.AddSlot(103, product, 0, 2, empty, nativeRecordCount: 0);
    Equal("(1/4)", CheckStockIndexes(audit, product, new long[] { 102, 103 }, new long[] { 102 }).Text);
});
Check("clearing a label on occupied storage does not publish a partial result", () =>
{
    var audit = Audit((73, 1));
    audit.AddSlot(102, null, 1, null, new[] { new WarehouseAudit.StoredBox(201, 184, 73) });
    audit.AddSlot(103, 73, 0, 2, Array.Empty<WarehouseAudit.StoredBox>());
    Equal(false, CheckStockIndexes(audit, 73, new long[] { 103 }, new long[] { 103 }).Available);
    Equal(true, audit.Get(73).Problems == WarehouseAudit.Problem.UnlabelledStock);
});
Check("occupied slots must be indexed even when a different empty slot is indexed", () =>
{
    var audit = Audit((73, 1));
    audit.AddSlot(102, 73, 1, 2, new[] { new WarehouseAudit.StoredBox(201, 184, 73) });
    audit.AddSlot(103, 73, 0, 2, Array.Empty<WarehouseAudit.StoredBox>());
    Equal(false, CheckStockIndexes(audit, 73, new long[] { 102, 103 }, new long[] { 103 }).Available);
    Equal(true, audit.Get(73).Problems == WarehouseAudit.Problem.IndexMismatch);
});
Check("missing labels, foreign or inactive slots, null sources and duplicate entries fail closed", () =>
{
    var valid = new long[] { 102 };
    var invalid = new (long[]? Labels, long[]? Operational)[]
    {
        (Array.Empty<long>(), valid), (null, valid), (valid, null),
        (new long[] { 102, 102 }, valid), (valid, new long[] { 102, 102 }),
        (new long[] { 102, 0 }, valid), (valid, new long[] { 0 }),
        (new long[] { 102, 103 }, valid), (valid, new long[] { 102, 103 }),
        (valid, new long[] { 104 })
    };
    foreach (var (labels, operational) in invalid)
    {
        var audit = Audit((73, 1), (74, 1));
        audit.AddSlot(102, 73, 0, 2, Array.Empty<WarehouseAudit.StoredBox>(), nativeRecordCount: 0);
        // 103 was excluded by the physical reader. 104 is assigned to a different product.
        audit.AddSlot(104, 74, 0, 3, Array.Empty<WarehouseAudit.StoredBox>(), nativeRecordCount: 0);
        Equal(false, CheckStockIndexes(audit, 73, labels, operational).Available);
        Equal(true, audit.Get(73).Problems == WarehouseAudit.Problem.IndexMismatch);
        Equal("(0/3)", CheckStockIndexes(audit, 74, new long[] { 104 }, Array.Empty<long>()).Text);
    }
});
Check("unconfirmed emptiness and unreadable capacity never excuse an index omission", () =>
{
    var empty = Array.Empty<WarehouseAudit.StoredBox>();
    var cases = new (int? Count, int? Capacity, WarehouseAudit.StoredBox[]? Boxes)[]
    {
        (0, null, empty), (0, -1, empty), (0, 2, null), (null, 2, empty),
        (1, 2, empty), (0, 2, new[] { new WarehouseAudit.StoredBox(201, 184, 73) })
    };
    foreach (var (count, capacity, boxes) in cases)
    {
        var audit = Audit((73, 1));
        audit.AddSlot(102, 73, count, capacity, boxes, nativeRecordCount: boxes?.Length);
        Equal(false, CheckStockIndexes(audit, 73, new long[] { 102 }, Array.Empty<long>()).Available);
        Equal(true, audit.Get(73).Problems.HasFlag(WarehouseAudit.Problem.IndexMismatch));
    }
    var filtered = Audit((73, 1));
    filtered.AddSlot(102, 73, 0, 2, empty, nativeRecordCount: 1);
    Equal(false, CheckStockIndexes(filtered, 73, new long[] { 102 }, Array.Empty<long>()).Available);
    var unknown = Audit((73, 1));
    unknown.AddSlot(102, 73, 0, 2, empty);
    Equal(false, CheckStockIndexes(unknown, 73, new long[] { 102 }, Array.Empty<long>()).Available);
});
Check("occupied slots in different racks aggregate and leave empty capacity intact", () =>
{
    var audit = Audit((73, 6));
    audit.AddSlot(102, 73, 1, 2, new[] { new WarehouseAudit.StoredBox(201, 184, 73) });
    audit.AddSlot(303, 73, 1, 4, new[] { new WarehouseAudit.StoredBox(202, 185, 73) });
    audit.AddSlot(504, 73, 0, 3, Array.Empty<WarehouseAudit.StoredBox>(), nativeRecordCount: 0);
    Equal("(2/9)", CheckStockIndexes(audit, 73, new long[] { 303, 504, 102 }, new long[] { 102, 303 }).Text);
});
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
