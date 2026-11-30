using System.Windows;
using TamaNotch.ViewModels;
using UserControl = System.Windows.Controls.UserControl;

namespace TamaNotch.Views;

/// <summary>
/// Panel sticky note (akun + catatan). Di island tampil sebagai grid (akun 4 kolom, catatan 2 kolom); saat dilepas ke
/// <see cref="NotesWindow"/> (<see cref="IsDetached"/>) daftar disusun vertikal satu kolom dan mengisi tinggi jendela.
/// </summary>
public partial class NotesPanel : UserControl
{
    /// <summary>Tinggi maksimum daftar di island agar island tidak memanjang tanpa batas.</summary>
    private const double IslandListMaxHeight = 360;

    public static readonly DependencyProperty IsDetachedProperty = DependencyProperty.Register(
        nameof(IsDetached), typeof(bool), typeof(NotesPanel), new PropertyMetadata(false, OnIsDetachedChanged));

    private static readonly DependencyPropertyKey AccountColumnsKey = DependencyProperty.RegisterReadOnly(
        nameof(AccountColumns), typeof(int), typeof(NotesPanel), new PropertyMetadata(4));

    private static readonly DependencyPropertyKey TextColumnsKey = DependencyProperty.RegisterReadOnly(
        nameof(TextColumns), typeof(int), typeof(NotesPanel), new PropertyMetadata(2));

    private static readonly DependencyPropertyKey ListMaxHeightKey = DependencyProperty.RegisterReadOnly(
        nameof(ListMaxHeight), typeof(double), typeof(NotesPanel), new PropertyMetadata(IslandListMaxHeight));

    public static readonly DependencyProperty AccountColumnsProperty = AccountColumnsKey.DependencyProperty;
    public static readonly DependencyProperty TextColumnsProperty = TextColumnsKey.DependencyProperty;
    public static readonly DependencyProperty ListMaxHeightProperty = ListMaxHeightKey.DependencyProperty;

    public event EventHandler? CloseRequested;

    public NotesPanel()
    {
        InitializeComponent();

        // Simpan saat kotak teks mana pun kehilangan fokus atau panel ditutup, agar ketikan tidak hilang.
        AddHandler(LostFocusEvent, new RoutedEventHandler((s, e) => (DataContext as MainViewModel)?.SaveNotes()), handledEventsToo: true);
        Unloaded += (s, e) => (DataContext as MainViewModel)?.SaveNotes();
    }

    /// <summary>Panel berada di jendela sendiri: susunan vertikal, tanpa tombol lepas.</summary>
    public bool IsDetached
    {
        get => (bool)GetValue(IsDetachedProperty);
        set => SetValue(IsDetachedProperty, value);
    }

    public int AccountColumns => (int)GetValue(AccountColumnsProperty);

    public int TextColumns => (int)GetValue(TextColumnsProperty);

    public double ListMaxHeight => (double)GetValue(ListMaxHeightProperty);

    private static void OnIsDetachedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var panel = (NotesPanel)d;
        var detached = (bool)e.NewValue;
        panel.SetValue(AccountColumnsKey, detached ? 1 : 4);
        panel.SetValue(TextColumnsKey, detached ? 1 : 2);
        panel.SetValue(ListMaxHeightKey, detached ? double.PositiveInfinity : IslandListMaxHeight);
        // Di jendela, daftar mengambil sisa tinggi sehingga scroll mengikuti ukuran jendela.
        panel.ListRow.Height = detached ? new GridLength(1, GridUnitType.Star) : GridLength.Auto;
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        (DataContext as MainViewModel)?.SaveNotes();
        CloseRequested?.Invoke(this, EventArgs.Empty);
    }
}
