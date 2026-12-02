using System.Drawing;
using System.Windows.Forms;

namespace MinecraftJarTools.Controls;

/// <summary>
/// ちらつきを抑えた DataGridView です。
/// </summary>
public sealed class BufferedDataGridView : DataGridView
{
    public BufferedDataGridView()
    {
        DoubleBuffered = true;
    }
}
