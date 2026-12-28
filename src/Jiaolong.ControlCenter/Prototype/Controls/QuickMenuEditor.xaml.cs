using System.Collections.ObjectModel;
using System.Numerics;
using Jiaolong_ControlCenter.Prototype.QuickMenu;
using Jiaolong_ControlCenter.Services;
using Jiaolong.Contracts.Models;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Foundation;
using Windows.UI;

namespace Jiaolong_ControlCenter.Prototype.Controls;

public sealed partial class QuickMenuEditor : UserControl
{
    private const int Columns = 3;
    private const double SurfaceWidth = 238;
    private const double TileSlotWidth = 68;
    private const double TileSlotHeight = 72;
    private const double TileVisualSize = 61;
    private const double DragActivationDistance = 4;

    private readonly Dictionary<QuickSettingKind, Border> tileElements = [];
    private readonly List<Border> slotGuides = [];
    private QuickMenuLayout layout = QuickMenuLayout.Default;
    private bool suppressOptionChanged;
    private int maxItems = QuickMenuLayout.MaxEnabledItems;
    private string? persistenceError;
    private Dictionary<QuickSettingKind, bool> currentAvailability = [];
    private int dragSourceIndex = -1;
    private int dragCurrentIndex = -1;
    private QuickSettingKind? draggedKind;
    private uint? dragPointerId;
    private Point dragStartPoint;
    private Point dragGrabOffset = new(TileVisualSize / 2d, TileVisualSize / 2d);
    private Point dragGhostTopLeft;
    private bool isDragging;
    private int dropSettleVersion;

    public bool ReducedMotion { get; set; }
    public ObservableCollection<QuickMenuOption> Options { get; private set; } = [];
    public ObservableCollection<QuickMenuPreviewSlot> PreviewItems { get; private set; } = [];
    public QuickMenuLayout Layout => layout;
    public event Action<QuickMenuLayout>? LayoutChanged;

    public QuickMenuEditor()
    {
        InitializeComponent();
        OptionsRepeater.ItemsSource = Options;
        MotionSpringHelper.AnimateOpacity(DropTargetIndicator, 0f, 0, true);
    }

    public void SetPersistenceStatus(string? message)
    {
        persistenceError = message;
        SelectionLimitText.Text = persistenceError ?? $"最多选择 {maxItems} 项";
    }

    public void ApplyLayout(QuickMenuLayout value, IReadOnlyDictionary<QuickSettingKind, bool>? availability = null,
        int maxItems = QuickMenuLayout.MaxEnabledItems)
    {
        if (maxItems is < 1 or > QuickMenuLayout.MaxEnabledItems) throw new ArgumentOutOfRangeException(nameof(maxItems));
        ResetDragState(releaseCapture: true);
        this.maxItems = maxItems;
        currentAvailability = availability is null ? new Dictionary<QuickSettingKind, bool>() : new Dictionary<QuickSettingKind, bool>(availability);
        SelectionLimitText.Text = persistenceError ?? $"最多选择 {maxItems} 项";
        double surfaceHeight = maxItems <= 6 ? 164 : 238;
        PreviewSurface.Height = SlotGuidesCanvas.Height = PreviewTilesCanvas.Height = surfaceHeight;
        layout = new QuickMenuLayout(value.EnabledOrder.Distinct().Take(maxItems).ToArray()) { Order = value.Order };
        var nextOptions = new ObservableCollection<QuickMenuOption>();
        foreach (var item in QuickMenuCatalog.CreateDefault())
        {
            if (item.Kind == QuickSettingKind.StrongCooling && !currentAvailability.GetValueOrDefault(item.Kind)) continue;
            var option = new QuickMenuOption(item)
            {
                IsAvailable = QuickMenuCatalog.IsLocal(item.Kind) || item.IsAction || availability?.TryGetValue(item.Kind, out var available) == true && available,
                IsEnabled = layout.EnabledOrder.Contains(item.Kind)
            };
            nextOptions.Add(option);
        }
        Options = nextOptions;
        OptionsRepeater.ItemsSource = Options;
        RebuildSlotGuides();
        RebuildPreview(animate: false);
        RefreshSelectionAvailability();
    }

    public void SetAvailability(QuickSettingKind kind, bool available)
    {
        bool changed = currentAvailability.GetValueOrDefault(kind) != available;
        currentAvailability[kind] = available;
        if (kind == QuickSettingKind.StrongCooling && changed)
        {
            ApplyLayout(layout, currentAvailability, maxItems);
            return;
        }
        var option = Options.FirstOrDefault(item => item.Item.Kind == kind);
        if (option is not null && !option.Item.IsAction)
        {
            option.IsAvailable = QuickMenuCatalog.IsLocal(kind) || available;
            RefreshSelectionAvailability();
        }
    }

    private void OnOptionChanged(object sender, RoutedEventArgs args)
    {
        if (suppressOptionChanged || sender is not ToggleButton { Tag: QuickSettingKind kind } toggle) return;
        var option = Options.FirstOrDefault(candidate => candidate.Item.Kind == kind);
        if (option is null) return;
        var enabled = toggle.IsChecked == true;
        SynchronizeOptionToggle(toggle, useTransitions: true);
        if (layout.EnabledOrder.Contains(kind) == enabled) return;
        option.IsEnabled = enabled;
        layout = layout.Toggle(kind, enabled, maxItems);
        suppressOptionChanged = true;
        try
        {
            foreach (var candidate in Options)
                candidate.IsEnabled = layout.EnabledOrder.Contains(candidate.Item.Kind);
        }
        finally
        {
            suppressOptionChanged = false;
        }
        RefreshSelectionAvailability();
        RebuildPreview(animate: true);
        LayoutChanged?.Invoke(layout);
    }

    private void OnOptionToggleLoaded(object sender, RoutedEventArgs args)
    {
        if (sender is ToggleButton toggle)
            SynchronizeOptionToggle(toggle, useTransitions: false);
    }

    private static void SynchronizeOptionToggle(ToggleButton toggle, bool useTransitions) =>
        VisualStateManager.GoToState(toggle, toggle.IsChecked == true ? "Checked" : "Unchecked", useTransitions);

    private void OnPreviewPointerEntered(object sender, PointerRoutedEventArgs e)
    {
        if (!isDragging) TrySetCursor(InputSystemCursorShape.Hand);
    }

    private void OnPreviewPointerExited(object sender, PointerRoutedEventArgs e)
    {
        if (!isDragging) TrySetCursor(InputSystemCursorShape.Arrow);
    }

    private void OnPreviewPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        var pointerPoint = e.GetCurrentPoint(DragHitLayer);
        if (pointerPoint.PointerDeviceType == PointerDeviceType.Mouse && !pointerPoint.Properties.IsLeftButtonPressed)
            return;

        int hitIndex = ResolveVisualSlotIndex(pointerPoint.Position);
        if (hitIndex < 0 || hitIndex >= PreviewItems.Count || !PreviewItems[hitIndex].IsFilled)
            return;

        ++dropSettleVersion;
        DragGhost.Visibility = Visibility.Collapsed;
        DragGhostShadow.Visibility = Visibility.Collapsed;
        MotionSpringHelper.SnapTranslation(DragGhost, Vector3.Zero);
        MotionSpringHelper.SnapTranslation(DragGhostShadow, Vector3.Zero);

        dragSourceIndex = hitIndex;
        dragCurrentIndex = hitIndex;
        draggedKind = PreviewItems[hitIndex].Option!.Item.Kind;
        dragPointerId = e.Pointer.PointerId;
        dragStartPoint = pointerPoint.Position;
        double currentHeight = PreviewSurface.Height > 0 ? PreviewSurface.Height : (maxItems <= 6 ? 164 : 238);
        var slotOrigin = SlotOrigin(hitIndex, currentHeight, maxItems);
        dragGrabOffset = new Point(
            Math.Clamp(pointerPoint.Position.X - slotOrigin.X, 0, DragGhost.Width),
            Math.Clamp(pointerPoint.Position.Y - slotOrigin.Y, 0, DragGhost.Height));
        isDragging = false;
        DragHitLayer.CapturePointer(e.Pointer);

        if (tileElements.TryGetValue(draggedKind.Value, out var pressedTile))
            MotionSpringHelper.AnimateScale(pressedTile, new Vector3(0.94f, 0.94f, 1f), MotionSpringPreset.Snappy, ReducedMotion);

        e.Handled = true;
    }

    private void OnPreviewPointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (dragSourceIndex < 0 || dragPointerId != e.Pointer.PointerId) return;

        var pos = e.GetCurrentPoint(DragHitLayer).Position;
        if (!isDragging)
        {
            double dx = pos.X - dragStartPoint.X;
            double dy = pos.Y - dragStartPoint.Y;
            if ((dx * dx) + (dy * dy) < DragActivationDistance * DragActivationDistance) return;

            isDragging = true;
            TrySetCursor(InputSystemCursorShape.SizeAll);
            if (draggedKind is { } kind && tileElements.TryGetValue(kind, out var tile))
            {
                MotionSpringHelper.AnimateScale(tile, Vector3.One, MotionSpringPreset.Snappy, reducedMotion: true);
                MotionSpringHelper.AnimateOpacity(tile, 0f, 80, ReducedMotion);
            }
            if (dragCurrentIndex >= 0 && dragCurrentIndex < PreviewItems.Count && PreviewItems[dragCurrentIndex].Option is { } activeOption)
            {
                DragGhostIcon.Source = new BitmapImage(new Uri(activeOption.Item.IconSource));
                DragGhost.Visibility = Visibility.Visible;
                DragGhostShadow.Visibility = Visibility.Visible;
                MotionSpringHelper.SnapTranslation(DragGhost, Vector3.Zero);
                MotionSpringHelper.SnapTranslation(DragGhostShadow, Vector3.Zero);
                MotionSpringHelper.AnimateScale(DragGhost, new Vector3(1.10f, 1.10f, 1f), MotionSpringPreset.Bouncy, ReducedMotion);
                MotionSpringHelper.AnimateScale(DragGhostShadow, new Vector3(1.14f, 1.14f, 1f), MotionSpringPreset.Bouncy, ReducedMotion);
                ShowDropTargetAt(dragCurrentIndex, animate: false);
            }
        }

        UpdateDragGhostPosition(pos);
        int filledCount = PreviewItems.Count(slot => slot.IsFilled);
        var ghostCenter = new Point(dragGhostTopLeft.X + (DragGhost.Width / 2d), dragGhostTopLeft.Y + (DragGhost.Height / 2d));
        int targetIndex = ResolveVisualDropIndex(ghostCenter, filledCount);
        if (targetIndex >= 0 && targetIndex != dragCurrentIndex && targetIndex < PreviewItems.Count)
        {
            MovePreviewSlot(dragCurrentIndex, targetIndex);
            dragCurrentIndex = targetIndex;
            ShowDropTargetAt(dragCurrentIndex, animate: true);
        }

        e.Handled = true;
    }

    private void OnPreviewPointerReleased(object sender, PointerRoutedEventArgs e)
    {
        if (dragPointerId != e.Pointer.PointerId) return;
        CompleteDrag(commit: isDragging && dragCurrentIndex != dragSourceIndex, pointer: e.Pointer, cancelled: false);
        e.Handled = true;
    }

    private void OnPreviewPointerCaptureLost(object sender, PointerRoutedEventArgs e)
    {
        if (dragPointerId != e.Pointer.PointerId) return;
        CompleteDrag(commit: isDragging && dragCurrentIndex != dragSourceIndex, pointer: null, cancelled: false);
    }

    private void OnPreviewPointerCanceled(object sender, PointerRoutedEventArgs e)
    {
        if (dragPointerId != e.Pointer.PointerId) return;
        bool shouldRebuild = isDragging && dragCurrentIndex != dragSourceIndex;
        CompleteDrag(commit: false, pointer: e.Pointer, cancelled: true);
        if (shouldRebuild) RebuildPreview(animate: true);
    }

    private void CompleteDrag(bool commit, Pointer? pointer, bool cancelled)
    {
        bool wasDragging = isDragging;
        int finalSlot = dragCurrentIndex;
        var kind = draggedKind;
        var releasePoint = dragGhostTopLeft;

        dragSourceIndex = -1;
        dragCurrentIndex = -1;
        draggedKind = null;
        dragPointerId = null;
        isDragging = false;
        TrySetCursor(InputSystemCursorShape.Hand);

        if (pointer is not null) DragHitLayer.ReleasePointerCapture(pointer);
        else DragHitLayer.ReleasePointerCaptures();

        MotionSpringHelper.AnimateOpacity(DropTargetIndicator, 0f, 140, ReducedMotion);

        if (wasDragging && !cancelled && kind is { } activeKind && finalSlot >= 0)
        {
            if (commit)
                CommitPreviewOrder();

            SettleDraggedTile(activeKind, finalSlot, releasePoint);
            return;
        }

        if (kind is { } pressedKind && tileElements.TryGetValue(pressedKind, out var pressedTile))
        {
            MotionSpringHelper.AnimateScale(pressedTile, Vector3.One, MotionSpringPreset.Snappy, ReducedMotion);
            MotionSpringHelper.AnimateOpacity(pressedTile, 1f, 120, ReducedMotion);
        }
        DragGhost.Visibility = Visibility.Collapsed;
        DragGhostShadow.Visibility = Visibility.Collapsed;
    }

    private void SettleDraggedTile(QuickSettingKind kind, int targetSlot, Point releaseTopLeft)
    {
        var origin = SlotOrigin(targetSlot, PreviewSurface.Height, maxItems);
        if (ReducedMotion || MotionSpringHelper.ShouldReduceMotion(ReducedMotion))
        {
            DragGhost.Visibility = Visibility.Collapsed;
            DragGhostShadow.Visibility = Visibility.Collapsed;
            if (tileElements.TryGetValue(kind, out var tile))
            {
                MotionSpringHelper.SnapTranslation(tile, new Vector3((float)origin.X, (float)origin.Y, 0f));
                MotionSpringHelper.AnimateOpacity(tile, 1f, 0, true);
            }
            return;
        }

        int version = ++dropSettleVersion;
        // Anchor DragGhost at the target slot and spring-fly from release delta to zero!
        Canvas.SetLeft(DragGhost, origin.X);
        Canvas.SetTop(DragGhost, origin.Y);
        Canvas.SetLeft(DragGhostShadow, origin.X - 2);
        Canvas.SetTop(DragGhostShadow, origin.Y + 4);
        var delta = new Vector3((float)(releaseTopLeft.X - origin.X), (float)(releaseTopLeft.Y - origin.Y), 0f);
        MotionSpringHelper.SnapTranslation(DragGhost, delta);
        MotionSpringHelper.SnapTranslation(DragGhostShadow, delta);

        MotionSpringHelper.AnimateTranslation(DragGhost, Vector3.Zero, MotionSpringPreset.Bouncy, ReducedMotion);
        MotionSpringHelper.AnimateTranslation(DragGhostShadow, Vector3.Zero, MotionSpringPreset.Bouncy, ReducedMotion);
        MotionSpringHelper.AnimateScale(DragGhost, Vector3.One, MotionSpringPreset.Bouncy, ReducedMotion);
        MotionSpringHelper.AnimateScale(DragGhostShadow, Vector3.One, MotionSpringPreset.Bouncy, ReducedMotion);
        MotionSpringHelper.AnimateOpacity(DragGhostShadow, 0f, 180, ReducedMotion);

        if (tileElements.TryGetValue(kind, out var targetTile))
            MotionSpringHelper.SnapTranslation(targetTile, new Vector3((float)origin.X, (float)origin.Y, 0f));

        _ = FinishDropSettleAsync(version, kind);
    }

    private async Task FinishDropSettleAsync(int version, QuickSettingKind kind)
    {
        try { await Task.Delay(210); }
        catch { return; }
        if (version != dropSettleVersion) return;

        if (tileElements.TryGetValue(kind, out var tile))
            MotionSpringHelper.AnimateOpacity(tile, 1f, 70, ReducedMotion);
        DragGhost.Visibility = Visibility.Collapsed;
        DragGhostShadow.Visibility = Visibility.Collapsed;
        DragGhostShadow.Opacity = 1;
        MotionSpringHelper.SnapTranslation(DragGhost, Vector3.Zero);
        MotionSpringHelper.SnapTranslation(DragGhostShadow, Vector3.Zero);
    }

    private void ResetDragState(bool releaseCapture, Pointer? pointer = null)
    {
        ++dropSettleVersion;
        dragSourceIndex = -1;
        dragCurrentIndex = -1;
        draggedKind = null;
        dragPointerId = null;
        isDragging = false;
        DragGhost.Visibility = Visibility.Collapsed;
        DragGhostShadow.Visibility = Visibility.Collapsed;
        MotionSpringHelper.SnapTranslation(DragGhost, Vector3.Zero);
        MotionSpringHelper.SnapTranslation(DragGhostShadow, Vector3.Zero);
        MotionSpringHelper.AnimateOpacity(DropTargetIndicator, 0f, 0, true);
        foreach (var tile in tileElements.Values)
        {
            MotionSpringHelper.AnimateScale(tile, Vector3.One, MotionSpringPreset.Snappy, true);
            MotionSpringHelper.AnimateOpacity(tile, 1f, 0, true);
        }
        if (!releaseCapture) return;
        if (pointer is not null) DragHitLayer.ReleasePointerCapture(pointer);
        else DragHitLayer.ReleasePointerCaptures();
    }

    private void UpdateDragGhostPosition(Point pointerPosition)
    {
        double surfaceWidth = DragHitLayer.ActualWidth > 0 ? DragHitLayer.ActualWidth : SurfaceWidth;
        double surfaceHeight = DragHitLayer.ActualHeight > 0 ? DragHitLayer.ActualHeight : (maxItems <= 6 ? 164 : 238);
        dragGhostTopLeft = ComputeGhostTopLeft(pointerPosition, dragGrabOffset, DragGhost.Width, DragGhost.Height, surfaceWidth, surfaceHeight);
        Canvas.SetLeft(DragGhost, dragGhostTopLeft.X);
        Canvas.SetTop(DragGhost, dragGhostTopLeft.Y);
        Canvas.SetLeft(DragGhostShadow, dragGhostTopLeft.X - 2);
        Canvas.SetTop(DragGhostShadow, dragGhostTopLeft.Y + 6);
    }

    internal static Point ComputeGhostTopLeft(Point pointerPosition, Point grabOffset, double ghostWidth, double ghostHeight,
        double surfaceWidth, double surfaceHeight)
    {
        double maxX = Math.Max(0, surfaceWidth - ghostWidth);
        double maxY = Math.Max(0, surfaceHeight - ghostHeight);
        double left = Math.Clamp(pointerPosition.X - grabOffset.X, 0, maxX);
        double top = Math.Clamp(pointerPosition.Y - grabOffset.Y, 0, maxY);
        return new Point(left, top);
    }

    private void ShowDropTargetAt(int slotIndex, bool animate)
    {
        var origin = SlotOrigin(slotIndex, PreviewSurface.Height, maxItems);
        var target = new Vector3((float)origin.X, (float)origin.Y, 0f);
        if (animate)
            MotionSpringHelper.AnimateTranslation(DropTargetIndicator, target, MotionSpringPreset.Snappy, ReducedMotion);
        else
            MotionSpringHelper.SnapTranslation(DropTargetIndicator, target);
        MotionSpringHelper.AnimateOpacity(DropTargetIndicator, 1f, animate ? 120 : 0, ReducedMotion);
    }

    private void MovePreviewSlot(int fromIndex, int toIndex)
    {
        PreviewItems.Move(fromIndex, toIndex);
        AnimateAllTilePositions(animate: true, skipKind: draggedKind);
    }

    private void AnimateAllTilePositions(bool animate, QuickSettingKind? skipKind = null)
    {
        double height = PreviewSurface.Height > 0 ? PreviewSurface.Height : (maxItems <= 6 ? 164 : 238);
        for (int index = 0; index < PreviewItems.Count; index++)
        {
            var option = PreviewItems[index].Option;
            if (option is null || !tileElements.TryGetValue(option.Item.Kind, out var tile)) continue;
            var origin = SlotOrigin(index, height, maxItems);
            var target = new Vector3((float)origin.X, (float)origin.Y, 0f);
            if (skipKind == option.Item.Kind)
            {
                MotionSpringHelper.SnapTranslation(tile, target);
                continue;
            }
            if (animate)
                MotionSpringHelper.AnimateTranslation(tile, target, MotionSpringPreset.Smooth, ReducedMotion);
            else
                MotionSpringHelper.SnapTranslation(tile, target);
        }
    }

    private int ResolveVisualSlotIndex(Point position)
    {
        double surfaceWidth = DragHitLayer.ActualWidth > 0 ? DragHitLayer.ActualWidth : SurfaceWidth;
        double surfaceHeight = DragHitLayer.ActualHeight > 0 ? DragHitLayer.ActualHeight : (maxItems <= 6 ? 164 : 238);
        return HitTestSlotIndex(position.X, position.Y, surfaceWidth, surfaceHeight, maxItems);
    }

    private int ResolveVisualDropIndex(Point position, int filledCount)
    {
        if (filledCount <= 0) return -1;
        double surfaceWidth = DragHitLayer.ActualWidth > 0 ? DragHitLayer.ActualWidth : SurfaceWidth;
        double surfaceHeight = DragHitLayer.ActualHeight > 0 ? DragHitLayer.ActualHeight : (maxItems <= 6 ? 164 : 238);
        return ResolveDropSlotIndex(position.X, position.Y, surfaceWidth, surfaceHeight, maxItems, filledCount);
    }

    internal static Point SlotOrigin(int index, double surfaceHeight, int maxItems, double surfaceWidth = SurfaceWidth)
    {
        int rows = maxItems <= 6 ? 2 : 3;
        int col = index % Columns;
        int row = index / Columns;
        double gridLeft = (surfaceWidth - (Columns * TileSlotWidth)) / 2d;
        double gridTop = (surfaceHeight - (rows * TileSlotHeight)) / 2d;
        double cellOffsetX = (TileSlotWidth - TileVisualSize) / 2d;
        double cellOffsetY = (TileSlotHeight - TileVisualSize) / 2d;
        return new Point(gridLeft + (col * TileSlotWidth) + cellOffsetX, gridTop + (row * TileSlotHeight) + cellOffsetY);
    }

    internal static int HitTestSlotIndex(double x, double y, double surfaceWidth, double surfaceHeight, int maxItems)
    {
        int rows = maxItems <= 6 ? 2 : 3;
        double left = (surfaceWidth - (Columns * TileSlotWidth)) / 2d;
        double top = (surfaceHeight - (rows * TileSlotHeight)) / 2d;
        int column = (int)Math.Floor((x - left) / TileSlotWidth);
        int row = (int)Math.Floor((y - top) / TileSlotHeight);
        if (row < 0 || row >= rows || column < 0 || column >= Columns) return -1;
        int index = (row * Columns) + column;
        return index >= 0 && index < maxItems ? index : -1;
    }

    internal static int ResolveDropSlotIndex(double x, double y, double surfaceWidth, double surfaceHeight, int maxItems, int filledCount)
    {
        if (filledCount <= 0) return -1;
        int rows = maxItems <= 6 ? 2 : 3;
        double left = (surfaceWidth - (Columns * TileSlotWidth)) / 2d;
        double top = (surfaceHeight - (rows * TileSlotHeight)) / 2d;
        int column = Math.Clamp((int)Math.Floor((x - left) / TileSlotWidth), 0, Columns - 1);
        int row = Math.Clamp((int)Math.Floor((y - top) / TileSlotHeight), 0, rows - 1);
        int raw = (row * Columns) + column;
        return Math.Clamp(raw, 0, Math.Min(filledCount, maxItems) - 1);
    }

    private void CommitPreviewOrder()
    {
        var reordered = QuickMenuPreviewLayout.ToLayout(PreviewItems, maxItems);
        layout = layout.WithReorderedEnabled(reordered.EnabledOrder);
        suppressOptionChanged = true;
        try
        {
            foreach (var option in Options)
                option.IsEnabled = layout.EnabledOrder.Contains(option.Item.Kind);
        }
        finally
        {
            suppressOptionChanged = false;
        }
        RefreshSelectionAvailability();
        LayoutChanged?.Invoke(layout);
    }

    private void RefreshSelectionAvailability()
    {
        var hasRoom = layout.EnabledOrder.Count < maxItems;
        foreach (var option in Options)
            option.IsSelectable = option.IsAvailable && (option.IsEnabled || hasRoom);
    }

    private void RebuildSlotGuides()
    {
        while (slotGuides.Count < maxItems)
        {
            var guide = new Border
            {
                Width = TileVisualSize,
                Height = TileVisualSize,
                CornerRadius = new CornerRadius(11),
                BorderBrush = new SolidColorBrush(Color.FromArgb(48, 255, 255, 255)),
                BorderThickness = new Thickness(1)
            };
            SetQuickSurfaceBrush(guide, "ModeQuickActiveSurfaceBrush");
            slotGuides.Add(guide);
            SlotGuidesCanvas.Children.Insert(0, guide);
        }

        double height = PreviewSurface.Height > 0 ? PreviewSurface.Height : (maxItems <= 6 ? 164 : 238);
        for (int index = 0; index < slotGuides.Count; index++)
        {
            var guide = slotGuides[index];
            if (index >= maxItems)
            {
                guide.Visibility = Visibility.Collapsed;
                continue;
            }
            guide.Visibility = Visibility.Visible;
            var origin = SlotOrigin(index, height, maxItems);
            Canvas.SetLeft(guide, origin.X);
            Canvas.SetTop(guide, origin.Y);
        }
    }

    private void RebuildPreview(bool animate)
    {
        PreviewItems = new ObservableCollection<QuickMenuPreviewSlot>(QuickMenuPreviewLayout.Create(layout, Options, maxItems));
        double height = PreviewSurface.Height > 0 ? PreviewSurface.Height : (maxItems <= 6 ? 164 : 238);

        var activeKinds = new HashSet<QuickSettingKind>();
        for (int index = 0; index < PreviewItems.Count; index++)
        {
            if (PreviewItems[index].Option is not { } option) continue;
            var kind = option.Item.Kind;
            activeKinds.Add(kind);

            var origin = SlotOrigin(index, height, maxItems);
            var target = new Vector3((float)origin.X, (float)origin.Y, 0f);

            if (!tileElements.TryGetValue(kind, out var tile))
            {
                tile = CreateTileVisual(option.Item);
                tileElements[kind] = tile;
                PreviewTilesCanvas.Children.Add(tile);
                MotionSpringHelper.SnapTranslation(tile, target);
                if (animate)
                {
                    tile.Opacity = 1;
                    try
                    {
                        var visual = Microsoft.UI.Xaml.Hosting.ElementCompositionPreview.GetElementVisual(tile);
                        visual.CenterPoint = new Vector3((float)(TileVisualSize / 2d), (float)(TileVisualSize / 2d), 0f);
                        visual.Scale = new Vector3(0.86f, 0.86f, 1f);
                    }
                    catch { }
                    MotionSpringHelper.AnimateOpacity(tile, 1f, 160, ReducedMotion, fromOpacity: 0f);
                    MotionSpringHelper.AnimateScale(tile, Vector3.One, MotionSpringPreset.Bouncy, ReducedMotion);
                }
                else
                {
                    tile.Opacity = 1;
                    MotionSpringHelper.AnimateOpacity(tile, 1f, 0, true);
                    MotionSpringHelper.AnimateScale(tile, Vector3.One, MotionSpringPreset.Snappy, true);
                }
            }
            else if (animate)
            {
                if (kind != draggedKind)
                {
                    tile.Opacity = 1;
                    MotionSpringHelper.AnimateOpacity(tile, 1f, 0, true);
                }
                MotionSpringHelper.AnimateTranslation(tile, target, MotionSpringPreset.Smooth, ReducedMotion);
            }
            else
            {
                if (kind != draggedKind)
                {
                    tile.Opacity = 1;
                    MotionSpringHelper.AnimateOpacity(tile, 1f, 0, true);
                }
                MotionSpringHelper.SnapTranslation(tile, target);
            }
        }

        foreach (var obsolete in tileElements.Keys.Where(k => !activeKinds.Contains(k)).ToArray())
        {
            PreviewTilesCanvas.Children.Remove(tileElements[obsolete]);
            tileElements.Remove(obsolete);
        }
    }

    private static Border CreateTileVisual(QuickMenuItem item)
    {
        var border = new Border
        {
            Width = TileVisualSize,
            Height = TileVisualSize,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(11),
            RenderTransformOrigin = new Point(0.5, 0.5),
            Child = new Image
            {
                Source = new BitmapImage(new Uri(item.IconSource)),
                Width = 24,
                Height = 24,
                Stretch = Stretch.Uniform
            }
        };
        if (Application.Current.Resources.TryGetValue("ModeQuickActiveTintBrush", out var tint) && tint is Brush bg)
            border.Background = bg;
        if (Application.Current.Resources.TryGetValue("ModeAccentBrush", out var accent) && accent is Brush stroke)
            border.BorderBrush = stroke;
        return border;
    }

    private static void SetQuickSurfaceBrush(Border border, string resourceKey)
    {
        if (Application.Current.Resources.TryGetValue(resourceKey, out var value) && value is Brush brush)
            border.Background = brush;
    }

    private void TrySetCursor(InputSystemCursorShape shape)
    {
        try { ProtectedCursor = InputSystemCursor.Create(shape); }
        catch { }
    }
}
