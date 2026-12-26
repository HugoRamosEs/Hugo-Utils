using System.Numerics;
using System.Security.Cryptography;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Windows.UI.ViewManagement;

namespace HugoUtils.App.Controls;

/// <summary>
/// Roulette that slides its options and stops on the chosen one.
/// </summary>
/// <remarks>
/// Windows moves the cards outside the interface thread, and nothing runs while the roulette is still.
/// </remarks>
public sealed partial class Roulette : UserControl
{
    private const int CardWidth = 160;
    private const int CardHeight = 72;
    private const int CardStep = CardWidth + 8;

    // Cards on each side of the center that can be visible.
    private const int Side = 4;
    private const int Travel = 28;
    private const int Target = Side + Travel;
    private const int CardCount = Target + Side + 1;

    private static readonly TimeSpan s_duration = TimeSpan.FromSeconds(4);

    private readonly List<Border> _cards = [];
    private readonly CompositionPropertySet _state;
    private int _current = Side;
    private TaskCompletionSource? _spin;

    /// <summary>
    /// Initializes the roulette.
    /// </summary>
    public Roulette()
    {
        InitializeComponent();
        Visual root = ElementCompositionPreview.GetElementVisual(Root);
        root.Clip = root.Compositor.CreateInsetClip();
        _state = root.Compositor.CreatePropertySet();
        _state.InsertScalar("Center", 0);
        _state.InsertScalar("Position", GetCenter(_current));
        CreateCards();
    }

    /// <summary>
    /// Shows the options without moving, with the last one in the center.
    /// </summary>
    /// <param name="options">Texts of the options.</param>
    public void Show(IReadOnlyList<string> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        SetWinner(false);
        _current = Side;
        _state.InsertScalar("Position", GetCenter(_current));
        for (int index = 0; index < CardCount && options.Count > 0; index++)
        {
            GetText(index).Text = GetOption(options, options.Count - 1 + index - _current);
        }
    }

    /// <summary>
    /// Spins the roulette until it stops on an option.
    /// </summary>
    /// <param name="options">Texts of the options.</param>
    /// <param name="winner">Position of the chosen option.</param>
    /// <returns>Task that ends when the roulette stops.</returns>
    public async Task SpinAsync(IReadOnlyList<string> options, int winner)
    {
        ArgumentNullException.ThrowIfNull(options);
        SetWinner(false);

        // The visible cards move to the start of the strip, so the change is not noticed.
        for (int index = 0; index < CardCount; index++)
        {
            GetText(index).Text = index <= Side * 2
                ? GetText(_current - Side + index).Text
                : GetOption(options, winner + index - Target);
        }

        _current = Target;
        if (new UISettings().AnimationsEnabled)
        {
            _spin = new TaskCompletionSource();
            StartAnimation(_spin);
            await _spin.Task;
        }

        _state.StopAnimation("Position");
        _state.InsertScalar("Position", GetCenter(Target));
        SetWinner(true);
    }

    private static float GetCenter(int index) => (index * CardStep) + (CardWidth / 2f);

    // The options repeat in the same order, as in a real roulette.
    private static string GetOption(IReadOnlyList<string> options, int index) =>
        options[((index % options.Count) + options.Count) % options.Count];

    private void CreateCards()
    {
        Visual strip = ElementCompositionPreview.GetElementVisual(Strip);
        ElementCompositionPreview.SetIsTranslationEnabled(Strip, true);
        Compositor compositor = strip.Compositor;
        ExpressionAnimation slide = compositor.CreateExpressionAnimation("Vector3(state.Center - state.Position, 0, 0)");
        slide.SetReferenceParameter("state", _state);
        strip.StartAnimation("Translation", slide);

        // The cards get smaller and fade as they move away from the center.
        ExpressionAnimation scale = compositor.CreateExpressionAnimation(
            "Vector3(1, 1, 1) * (1 - 0.2 * Min(Abs(card - state.Position) / 336, 1))");
        ExpressionAnimation opacity = compositor.CreateExpressionAnimation(
            "1 - 0.8 * Min(Abs(card - state.Position) / 504, 1)");
        scale.SetReferenceParameter("state", _state);
        opacity.SetReferenceParameter("state", _state);
        for (int index = 0; index < CardCount; index++)
        {
            Border card = new()
            {
                Width = CardWidth,
                Height = CardHeight,
                Style = (Style)Resources["OptionStyle"],
                Child = new TextBlock { Style = (Style)Resources["OptionTextStyle"] },
            };
            Canvas.SetLeft(card, index * CardStep);
            Strip.Children.Add(card);
            _cards.Add(card);

            Visual visual = ElementCompositionPreview.GetElementVisual(card);
            visual.CenterPoint = new Vector3(CardWidth / 2f, CardHeight / 2f, 0);
            scale.SetScalarParameter("card", GetCenter(index));
            opacity.SetScalarParameter("card", GetCenter(index));
            visual.StartAnimation("Scale", scale);
            visual.StartAnimation("Opacity", opacity);
        }
    }

    // It slows down until it stops near the center of the card, and then it settles.
    private void StartAnimation(TaskCompletionSource spin)
    {
        Compositor compositor = _state.Compositor;
        int deviation = RandomNumberGenerator.GetInt32(-CardWidth / 3, CardWidth / 3);
        ScalarKeyFrameAnimation animation = compositor.CreateScalarKeyFrameAnimation();
        animation.Duration = s_duration;
        animation.InsertKeyFrame(0, GetCenter(Side));
        animation.InsertKeyFrame(
            0.9f,
            GetCenter(Target) + deviation,
            compositor.CreateCubicBezierEasingFunction(new Vector2(0.12f, 0.7f), new Vector2(0.15f, 1)));
        animation.InsertKeyFrame(
            1,
            GetCenter(Target),
            compositor.CreateCubicBezierEasingFunction(new Vector2(0.4f, 0), new Vector2(0.2f, 1)));

        CompositionScopedBatch batch = compositor.CreateScopedBatch(CompositionBatchTypes.Animation);
        _state.StartAnimation("Position", animation);
        batch.End();
        batch.Completed += (_, _) => spin.TrySetResult();
    }

    private void SetWinner(bool isWinner)
    {
        _cards[_current].Style = (Style)Resources[isWinner ? "WinnerStyle" : "OptionStyle"];
        GetText(_current).Style = (Style)Resources[isWinner ? "WinnerTextStyle" : "OptionTextStyle"];
    }

    private TextBlock GetText(int index) => (TextBlock)_cards[index].Child;

    private void OnSizeChanged(object sender, SizeChangedEventArgs e) =>
        _state.InsertScalar("Center", (float)e.NewSize.Width / 2);

    // Leaving the page ends the spin at once.
    private void OnUnloaded(object sender, RoutedEventArgs e) => _spin?.TrySetResult();
}
