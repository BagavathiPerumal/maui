#nullable disable
using System;
using Microsoft.Maui.Graphics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using UWPApp = Microsoft.UI.Xaml.Application;
using UWPControls = Microsoft.UI.Xaml.Controls;
using WScrollMode = Microsoft.UI.Xaml.Controls.ScrollMode;
using WVisibility = Microsoft.UI.Xaml.Visibility;

namespace Microsoft.Maui.Controls.Platform
{
	internal partial class FormsGridView : GridView, IEmptyView
	{
		int _span;
		ItemsWrapGrid _wrapGrid;
		ContentControl _emptyViewContentControl;
		ScrollViewer _scrollViewer;
		FrameworkElement _emptyView;
		View _formsEmptyView;
		Orientation _orientation;
		ItemSizingStrategy _itemSizingStrategy;
		bool _updatingItemSize;
		double _measuredItemWidth;

		public FormsGridView()
		{
			// Using the full style for this control, because for some reason on 16299 we can't set the ControlTemplate
			// (it just fails silently saying it can't find the resource key)
			DefaultStyleKey = typeof(FormsGridView);

			RegisterPropertyChangedCallback(ItemsPanelProperty, ItemsPanelChanged);
			RegisterPropertyChangedCallback(ItemsSourceProperty, ResetMeasuredItemWidth);
			RegisterPropertyChangedCallback(ItemTemplateProperty, ResetMeasuredItemWidth);
			RegisterPropertyChangedCallback(ItemContainerStyleProperty, ResetMeasuredItemWidth);

			ChoosingItemContainer += OnChoosingItemContainer;
			ContainerContentChanging += OnContainerContentChanging;
		}

		public ItemSizingStrategy ItemSizingStrategy
		{
			get => _itemSizingStrategy;
			set
			{
				if (_itemSizingStrategy == value)
				{
					return;
				}

				_itemSizingStrategy = value;
				ResetMeasuredItemWidth();
				if (_wrapGrid is not null)
				{
					UpdateItemSize();
				}
			}
		}

		public int Span
		{
			get => _span;
			set
			{
				if (_span != value)
				{
					ResetMeasuredItemWidth();
				}
				_span = value;
				if (_wrapGrid != null)
				{
					UpdateItemSize();
				}
			}
		}

		public static readonly DependencyProperty EmptyViewVisibilityProperty =
			DependencyProperty.Register(nameof(EmptyViewVisibility), typeof(Visibility),
				typeof(FormsGridView), new PropertyMetadata(WVisibility.Collapsed, EmptyViewVisibilityChanged));

		static void EmptyViewVisibilityChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
		{
			if (d is FormsGridView gridView)
			{
				// Update this manually; normally we'd just bind this, but TemplateBinding doesn't seem to work
				// for WASDK right now.
				gridView.UpdateEmptyViewVisibility((WVisibility)e.NewValue);
			}
		}

		public WVisibility EmptyViewVisibility
		{
			get { return (WVisibility)GetValue(EmptyViewVisibilityProperty); }
			set { SetValue(EmptyViewVisibilityProperty, value); }
		}

		public Orientation Orientation
		{
			get => _orientation;
			set
			{
				if (_orientation != value)
				{
					ResetMeasuredItemWidth();
				}
				_orientation = value;
				if (_orientation == Orientation.Horizontal)
				{
					ItemsPanel = (ItemsPanelTemplate)UWPApp.Current.Resources["HorizontalGridItemsPanel"];
					ScrollViewer.SetHorizontalScrollMode(this, WScrollMode.Auto);
					ScrollViewer.SetHorizontalScrollBarVisibility(this, UWPControls.ScrollBarVisibility.Auto);
				}
				else
				{
					ItemsPanel = (ItemsPanelTemplate)UWPApp.Current.Resources["VerticalGridItemsPanel"];
				}
			}
		}

		void FindItemsWrapGrid()
		{
			var wrapGrid = this.GetFirstDescendant<ItemsWrapGrid>();
			if (!ReferenceEquals(_wrapGrid, wrapGrid))
			{
				if (_wrapGrid is not null)
				{
					_wrapGrid.SizeChanged -= WrapGridSizeChanged;
				}

				_wrapGrid = wrapGrid;
				_measuredItemWidth = 0;
			}

			if (_wrapGrid == null)
			{
				return;
			}

			_wrapGrid.SizeChanged -= WrapGridSizeChanged;
			_wrapGrid.SizeChanged += WrapGridSizeChanged;

			UpdateItemSize();
		}

		void OnChoosingItemContainer(ListViewBase sender, ChoosingItemContainerEventArgs args)
		{
			FindItemsWrapGrid();
		}

		void OnContainerContentChanging(ListViewBase sender, ContainerContentChangingEventArgs args)
		{
			if (args.InRecycleQueue || _orientation != Orientation.Horizontal ||
				ItemSizingStrategy != ItemSizingStrategy.MeasureAllItems)
			{
				return;
			}

			if (args.Phase == 0)
			{
				args.RegisterUpdateCallback(1, OnContainerContentChanging);
			}
			else
			{
				FindItemsWrapGrid();
			}
		}

		void ResetMeasuredItemWidth(DependencyObject sender, DependencyProperty property)
		{
			ResetMeasuredItemWidth();
			if (property == ItemContainerStyleProperty)
			{
				UpdateItemSize();
			}
		}

		void ResetMeasuredItemWidth()
		{
			_measuredItemWidth = 0;
			_wrapGrid?.ClearValue(ItemsWrapGrid.ItemWidthProperty);
		}

		void WrapGridSizeChanged(object sender, SizeChangedEventArgs e)
		{
			UpdateItemSize();
		}

		void ScrollViewerSizeChanged(object sender, SizeChangedEventArgs e)
		{
			UpdateItemSize();
		}

		void UpdateItemSize()
		{
			if (_wrapGrid is null || _updatingItemSize)
			{
				return;
			}

			_updatingItemSize = true;
			try
			{
				// Avoid the ItemWrapGrid grow beyond what this grid view is configured to
				_wrapGrid.MaximumRowsOrColumns = Span;

				if (_orientation == Orientation.Horizontal)
				{
					_wrapGrid.ItemHeight = Math.Floor(_wrapGrid.ActualHeight / Span);
					if (ItemSizingStrategy == ItemSizingStrategy.MeasureAllItems)
					{
						// WinUI otherwise derives the horizontal item width from the first realized item.
						var measuredWidth = _measuredItemWidth;
						var constraint = new global::Windows.Foundation.Size(double.PositiveInfinity, _wrapGrid.ItemHeight);
						var childCount = VisualTreeHelper.GetChildrenCount(_wrapGrid);
						for (var i = 0; i < childCount; i++)
						{
							if (VisualTreeHelper.GetChild(_wrapGrid, i) is GridViewItem container)
							{
								container.Measure(constraint);
								measuredWidth = Math.Max(measuredWidth, container.DesiredSize.Width);
							}
						}

						var itemWidth = measuredWidth;
						if (ItemTemplate is null && _scrollViewer is not null && _scrollViewer.ViewportWidth > 0)
						{
							itemWidth = Math.Max(itemWidth, Math.Floor(_scrollViewer.ViewportWidth / Span));
						}

						if (itemWidth > 0 && _wrapGrid.ItemWidth != itemWidth)
						{
							_wrapGrid.ItemWidth = itemWidth;
						}
						_measuredItemWidth = measuredWidth;
					}
					else
					{
						_wrapGrid.ClearValue(ItemsWrapGrid.ItemWidthProperty);
					}
				}
				else if (Span > 1)
				{
					_wrapGrid.ItemWidth = Math.Floor(_wrapGrid.ActualWidth / Span);
				}
				else
				{
					_wrapGrid.ClearValue(ItemsWrapGrid.ItemWidthProperty);
				}
			}
			finally
			{
				_updatingItemSize = false;
			}
		}

		void ItemsPanelChanged(DependencyObject sender, DependencyProperty dp)
		{
			FindItemsWrapGrid();
		}

		public void SetEmptyView(FrameworkElement emptyView, View formsEmptyView)
		{
			_emptyView = emptyView;
			_formsEmptyView = formsEmptyView;

			if (_emptyViewContentControl != null)
			{
				_emptyViewContentControl.Content = emptyView;
				UpdateEmptyViewVisibility(EmptyViewVisibility);
			}
		}

		protected override void OnApplyTemplate()
		{
			base.OnApplyTemplate();

			_emptyViewContentControl = GetTemplateChild("EmptyViewContentControl") as ContentControl;

			var scrollViewer = GetTemplateChild("ScrollViewer") as ScrollViewer;
			if (_scrollViewer != scrollViewer)
			{
				if (_scrollViewer is not null)
				{
					_scrollViewer.SizeChanged -= ScrollViewerSizeChanged;
				}

				_scrollViewer = scrollViewer;
				if (_scrollViewer is not null)
				{
					_scrollViewer.SizeChanged += ScrollViewerSizeChanged;
				}
			}

			if (_emptyView != null && _emptyViewContentControl != null)
			{
				_emptyViewContentControl.Content = _emptyView;
				UpdateEmptyViewVisibility(EmptyViewVisibility);
			}
		}

		protected override global::Windows.Foundation.Size ArrangeOverride(global::Windows.Foundation.Size finalSize)
		{
			_formsEmptyView?.Arrange(new Rect(0, 0, finalSize.Width, finalSize.Height));

			return base.ArrangeOverride(finalSize);
		}

		protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
		{
			GroupFooterItemTemplateContext.EnsureSelectionDisabled(element, item);
			base.PrepareContainerForItemOverride(element, item);
		}

		void UpdateEmptyViewVisibility(WVisibility visibility)
		{
			if (_emptyViewContentControl is null)
			{
				return;
			}

			// Adjust the ScrollViewer's hit test visibility if it exists
			if (_scrollViewer is not null)
			{
				// When the empty view is visible, disable hit testing for the ScrollViewer.
				// This ensures that interactions are directed to the empty view instead of the ScrollViewer.
				// In the template, the empty view is placed below the ScrollViewer in the visual tree.
				_scrollViewer.IsHitTestVisible = visibility != WVisibility.Visible;
			}

			_emptyViewContentControl.Visibility = visibility;
		}
	}
}
