using App2d.EditorUi;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace App2d.Demos;

internal sealed class DemoGame : Game
{
    private readonly GraphicsDeviceManager _graphics;
    private readonly PersonDemo _demo = new();
    private ImGuiHost? _gui;

    internal DemoGame()
    {
        _graphics = new(this)
        {
            PreferredBackBufferWidth = 1200,
            PreferredBackBufferHeight = 780,
            SynchronizeWithVerticalRetrace = true,
            GraphicsProfile = GraphicsProfile.HiDef,
        };
        Window.Title = "App2d Person Demo";
        Window.AllowUserResizing = true;
        IsMouseVisible = true;
        IsFixedTimeStep = false;
    }

    protected override void LoadContent()
    {
        var surface = Control.FromHandle(Window.Handle);
        IImGuiPlatform input = surface is null ? new MonoGameImGuiPlatform(this) : new WinFormsImGuiPlatform(surface);
        _gui = new(GraphicsDevice, input);
        if (surface?.FindForm() is { } form)
        {
            form.MinimumSize = new(690, 530);
        }
    }

    protected override void UnloadContent()
    {
        _gui?.Dispose();
        _gui = null;
        base.UnloadContent();
    }

    protected override void Update(GameTime time)
    {
        if (IsActive && _gui is not null)
        {
            _demo.Update((float)time.ElapsedGameTime.TotalSeconds);
        }
        base.Update(time);
    }

    protected override void Draw(GameTime time)
    {
        if (_gui is null)
            return;

        GraphicsDevice.Clear(new Color4b(17, 22, 30));
        _gui.Begin((float)time.ElapsedGameTime.TotalSeconds);
        Ui.Root("Person", _demo.Draw);
        _gui.Render();
        base.Draw(time);
    }
}
