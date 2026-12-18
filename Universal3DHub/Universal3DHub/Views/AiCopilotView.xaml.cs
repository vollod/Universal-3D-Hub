using System.Windows;
using System.Windows.Controls;
using Universal3DHub.ViewModels;

namespace Universal3DHub.Views;

public partial class AiCopilotView : UserControl
{
    public AiCopilotView()
    {
        InitializeComponent();
    }

    private void I23dPanel_DragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop)
            ? DragDropEffects.Copy
            : DragDropEffects.None;
        e.Handled = true;
    }

    private void I23dPanel_Drop(object sender, DragEventArgs e)
    {
        if (DataContext is not AiCopilotViewModel vm)
        {
            return;
        }

        if (e.Data.GetData(DataFormats.FileDrop) is string[] files && files.Length > 0)
        {
            vm.SetI23dReferenceFromDrop(files[0]);
            e.Handled = true;
        }
    }
}
