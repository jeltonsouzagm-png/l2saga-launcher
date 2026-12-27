using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Saga.Launcher;

// Local guide. Opening an article never starts a check, launches the game or contacts a server.
public partial class MainWindow
{
    const int Home = -2, Guide = -1;
    static readonly int[] SlideArticles = { 6, 0, 4 };
    static readonly int[] GuideOrder = { 6, 0, 1, 2, 3, 4, 5 };
    readonly BitmapImage dawnImage = LoadArt("dawn.png");
    readonly BitmapImage duskImage = LoadArt("dusk.png");
    int slide, page = Home;
    bool articleFromGuide;

    static BitmapImage LoadArt(string name)
    {
        var image = new BitmapImage();
        image.BeginInit();
        image.UriSource = new Uri("pack://application:,,,/SagaLauncher;component/Assets/" + name);
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.EndInit();
        image.Freeze();
        return image;
    }

    // Zoom is relative to a centered cover crop. Focal offsets range from 0 (left/top) to 1 (right/bottom).
    static ImageBrush Crop(BitmapSource source, double aspect, double left, double top, double zoom = 1)
    {
        double ratio = aspect * source.PixelHeight / source.PixelWidth;
        double w = Math.Min(1, ratio) / zoom, h = Math.Min(1, 1 / ratio) / zoom;
        var brush = new ImageBrush(source)
        {
            Viewbox = new Rect(left * (1 - w), top * (1 - h), w, h),
            ViewboxUnits = BrushMappingMode.RelativeToBoundingBox, Stretch = Stretch.Fill
        };
        brush.Freeze();
        return brush;
    }

    sealed class GuideEntry
    {
        public int Id { get; }
        public string Title { get; }
        public string Description { get; }
        public ImageBrush? Thumbnail { get; }
        public double Height { get; }
        public double ThumbWidth { get; }
        public double ThumbHeight { get; }
        public double ArrowWidth { get; }
        public Thickness Rule { get; }
        public Visibility ImageVisibility => Thumbnail == null ? Visibility.Collapsed : Visibility.Visible;
        public Visibility ArrowVisibility => Thumbnail == null ? Visibility.Visible : Visibility.Collapsed;
        public GuideEntry(int id, ImageBrush? image, bool list, bool last)
        {
            Id = id;
            Title = PortalContent.Article(id, 0);
            Description = PortalContent.Article(id, 1);
            Thumbnail = image;
            Height = list ? 53 : 65;
            ThumbWidth = list ? 64 : 77;
            ThumbHeight = list ? 39 : 46;
            ArrowWidth = list ? 67 : 13;
            Rule = new Thickness(0, 0, 0, last ? 0 : 1);
        }
    }

    GuideEntry CreateEntry(int index, bool list, bool last)
    {
        double aspect = list ? 64d / 39 : 77d / 46;
        ImageBrush? photo = index switch
        {
            0 => Crop(duskImage, aspect, .99, .52, 2.04),
            1 => Crop(duskImage, aspect, .14, .14, 2.59),
            2 => Crop(dawnImage, aspect, .43, .42, 2.41),
            6 => Crop(dawnImage, aspect, .50, .28),
            _ => null
        };
        return new GuideEntry(index, photo, list, last);
    }

    static string Spaced(string text) => string.Join("\u2009", text.ToUpperInvariant().ToCharArray());

    void LocalizePortal()
    {
        SiteText.Text = PortalContent.Label("site");
        GuideLabel.Text = PortalContent.Label("guide");
        SagaHeading.Text = PortalContent.Label("news");
        CommunityHeading.Text = PortalContent.Label("community");
        GuideLink.Text = PortalContent.Label("all");
        BackText.Text = PortalContent.Label("back");
        FirstFolderLabel.Text = PortalContent.Label("select");
        QuickCheck.Content = PortalContent.Label("verify");
        QuickOpen.Content = PortalContent.Label("folder");
        QuickSelect.Content = PortalContent.Label("select");
        CancelButton.Content = PortalContent.Label("cancel").ToUpper(Localizer.Culture);
        MoreButton.ToolTip = PortalContent.Label("quick");
        AutomationProperties.SetName(MoreButton, PortalContent.Label("quick"));
        AutomationProperties.SetName(GuideButton, GuideLabel.Text);
        AutomationProperties.SetName(BackButton, BackText.Text);
        AutomationProperties.SetName(AllButton, GuideLink.Text);
        AutomationProperties.SetName(FirstFolderButton, FirstFolderLabel.Text);
        SagaEntries.ItemsSource = new[] { 0, 1, 2 }.Select(i => CreateEntry(i, false, i == 2)).ToArray();
        CommunityEntries.ItemsSource = new[] { 3, 4, 5 }.Select(i => CreateEntry(i, false, i == 5)).ToArray();
        GuideList.ItemsSource = GuideOrder.Select(i => CreateEntry(i, true, i == GuideOrder.Last())).ToArray();
        ShowSlide(slide);
        RenderPage();
    }

    void ShowSlide(int index)
    {
        slide = index;
        var chronicle = config.Get("Server.Chronicle", "INTERLUDE");
        BannerCategory.Text = Spaced(slide == 0 ? chronicle : PortalContent.Banner(slide, 0));
        RateLabel.Text = slide == 0 ? "  ·  " + Spaced(config.Get("Server.Rates", "20x")) : "";
        BannerTitle.Text = PortalContent.Banner(slide, 1) + Environment.NewLine + PortalContent.Banner(slide, 2);
        BannerLink.Text = PortalContent.Banner(slide, 3);
        AutomationProperties.SetName(ReadButton, BannerLink.Text);
        Scene.Margin = new Thickness(slide == 0 ? 105 : 0, 0, 0, 0);
        Scene.Fill = slide switch
        {
            0 => Crop(dawnImage, 630d / 295, .5, .29),
            1 => Crop(duskImage, 735d / 295, .5, .47),
            _ => Crop(dawnImage, 735d / 295, .05, .368, 1.58)
        };
        Scene.Opacity = slide == 2 ? .78 : 1;
        Shadow.Opacity = slide == 1 ? .87 : 1;
        for (int i = 0; i < Dots.Children.Count; i++)
        {
            var dot = (Button)Dots.Children[i];
            dot.Tag = slide == i ? "selected" : "";
            string label = PortalContent.Banner(i, 1) + " " + PortalContent.Banner(i, 2);
            dot.ToolTip = label;
            AutomationProperties.SetName(dot, label);
        }
    }

    void RenderPage()
    {
        HomePage.Visibility = page == Home ? Visibility.Visible : Visibility.Collapsed;
        GuidePage.Visibility = page == Home ? Visibility.Collapsed : Visibility.Visible;
        if (page == Home) return;
        bool list = page == Guide;
        PageTitle.Text = list ? PortalContent.Label("guide") : PortalContent.Article(page, 0);
        GuideList.Visibility = list ? Visibility.Visible : Visibility.Collapsed;
        Reading.Visibility = ArticleArt.Visibility = list ? Visibility.Collapsed : Visibility.Visible;
        if (list) return;
        BodyText.Text = PortalContent.Article(page, 2);
        BodyMore.Text = PortalContent.Article(page, 3);
        NextText.Text = PortalContent.Label(page is 4 or 5 ? "join" : "guide");
        AutomationProperties.SetName(ArticleAction, NextText.Text);
        ArticleArt.Fill = page switch
        {
            0 => Crop(duskImage, 735d / 238, .5, .49),
            1 => Crop(duskImage, 735d / 238, .18, .44, 1.42),
            2 => Crop(dawnImage, 735d / 238, .37, .47, 1.54),
            _ => Crop(dawnImage, 735d / 238, .50, .46)
        };
    }

    void GoHome() { page = Home; articleFromGuide = false; RenderPage(); }
    void ShowGuide() { page = Guide; articleFromGuide = false; RenderPage(); }
    void ShowArticle(int id) { articleFromGuide = page == Guide; page = id; RenderPage(); }
    void GoBack()
    {
        if (articleFromGuide) ShowGuide();
        else GoHome();
    }
    void Entry_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: GuideEntry item }) ShowArticle(item.Id);
    }
    void Slide_Click(object sender, RoutedEventArgs e) => ShowSlide(Dots.Children.IndexOf((Button)sender));
    void Read_Click(object sender, RoutedEventArgs e) => ShowArticle(SlideArticles[slide]);
    void Guide_Click(object sender, RoutedEventArgs e) => ShowGuide();
    void Back_Click(object sender, RoutedEventArgs e) => GoBack();
    void ArticleAction_Click(object sender, RoutedEventArgs e)
    {
        if (page is 4 or 5) OpenLink("Server.DiscordUrl");
        else ShowGuide();
    }

    void SetMenu(bool opened)
    {
        QuickMenu.Visibility = opened ? Visibility.Visible : Visibility.Collapsed;
        MoreIcon.RenderTransform = new RotateTransform(opened ? 180 : 0);
        if (opened && IsLoaded) QuickMenu.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
    }
    void More_Click(object sender, RoutedEventArgs e) => SetMenu(QuickMenu.Visibility != Visibility.Visible);
    void Window_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (!QuickMenu.IsMouseOver && !MoreButton.IsMouseOver) SetMenu(false);
    }
    void Window_Deactivated(object sender, EventArgs e)
    {
        if (QuickMenu.Visibility == Visibility.Visible) SetMenu(false);
    }
    void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape || LanguageSelector.IsDropDownOpen) return;
        if (SettingsOverlay.Visibility == Visibility.Visible) SetSettings(false);
        else if (QuickMenu.Visibility == Visibility.Visible) { SetMenu(false); MoreButton.Focus(); }
        else if (page != Home) GoBack();
        else return;
        e.Handled = true;
    }

    void SetSettings(bool opened)
    {
        SetMenu(false);
        MainSurface.IsEnabled = !opened;
        SettingsOverlay.Visibility = opened ? Visibility.Visible : Visibility.Collapsed;
        if (opened) DismissSettingsButton.Focus();
    }
}
