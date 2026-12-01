using System;
using System.Numerics;
using System.Runtime.InteropServices;
using ImGuiNET;
using Raylib_cs;
using static Raylib_cs.Raylib;

namespace UI
{
    public unsafe class rlImGui : IDisposable
    {
        private IntPtr _context;
        private Texture2D _fontTexture;

        public void Load(int width, int height)
        {
            _context = ImGui.CreateContext();
            ImGui.SetCurrentContext(_context);

            ImGuiIOPtr io = ImGui.GetIO();
            io.DisplaySize = new Vector2(width, height);
            io.DisplayFramebufferScale = Vector2.One;
            io.ConfigFlags |= ImGuiConfigFlags.NavEnableKeyboard;

            ImGui.StyleColorsDark();
            var style = ImGui.GetStyle();
            style.WindowRounding = 6f;
            style.FrameRounding = 4f;
            style.Alpha = 0.94f;

            ReloadFonts();
        }

        private void ReloadFonts()
        {
            ImGuiIOPtr io = ImGui.GetIO();
            io.Fonts.GetTexDataAsRGBA32(out byte* pixels, out int width, out int height, out int bytesPerPixel);

            Image image = new Image
            {
                Data = pixels,
                Width = width,
                Height = height,
                Mipmaps = 1,
                Format = PixelFormat.UncompressedR8G8B8A8
            };

            _fontTexture = LoadTextureFromImage(image);
            io.Fonts.SetTexID(new IntPtr(_fontTexture.Id));
            io.Fonts.ClearTexData();
        }

        public void Begin(float dt)
        {
            ImGui.SetCurrentContext(_context);
            ImGuiIOPtr io = ImGui.GetIO();

            io.DisplaySize = new Vector2(GetScreenWidth(), GetScreenHeight());
            io.DeltaTime = dt > 0f ? dt : 1f / 60f;

            Vector2 mousePos = GetMousePosition();
            io.AddMousePosEvent(mousePos.X, mousePos.Y);
            io.AddMouseButtonEvent(0, IsMouseButtonDown(MouseButton.Left));
            io.AddMouseButtonEvent(1, IsMouseButtonDown(MouseButton.Right));
            io.AddMouseButtonEvent(2, IsMouseButtonDown(MouseButton.Middle));

            Vector2 wheel = GetMouseWheelMoveV();
            io.AddMouseWheelEvent(wheel.X, wheel.Y);

            int key = GetCharPressed();
            while (key > 0)
            {
                io.AddInputCharacter((uint)key);
                key = GetCharPressed();
            }

            ImGui.NewFrame();
        }

        public void End()
        {
            ImGui.SetCurrentContext(_context);
            ImGui.Render();
            RenderDrawData(ImGui.GetDrawData());
        }

        private void RenderDrawData(ImDrawDataPtr drawData)
        {
            Rlgl.DrawRenderBatchActive();
            Rlgl.DisableBackfaceCulling();

            for (int n = 0; n < drawData.CmdListsCount; n++)
            {
                ImDrawListPtr cmdList = drawData.CmdLists[n];
                var vtxBuffer = cmdList.VtxBuffer;
                var idxBuffer = cmdList.IdxBuffer;

                for (int cmdi = 0; cmdi < cmdList.CmdBuffer.Size; cmdi++)
                {
                    ImDrawCmdPtr pcmd = cmdList.CmdBuffer[cmdi];
                    if (pcmd.UserCallback != IntPtr.Zero)
                        continue;

                    Vector2 pos = drawData.DisplayPos;
                    int rectX = (int)(pcmd.ClipRect.X - pos.X);
                    int rectY = (int)(pcmd.ClipRect.Y - pos.Y);
                    int rectW = (int)(pcmd.ClipRect.Z - pcmd.ClipRect.X);
                    int rectH = (int)(pcmd.ClipRect.W - pcmd.ClipRect.Y);

                    if (rectW <= 0 || rectH <= 0)
                        continue;

                    BeginScissorMode(rectX, rectY, rectW, rectH);

                    uint texId = (uint)pcmd.TextureId.ToInt64();
                    Rlgl.Begin(DrawMode.Triangles);
                    Rlgl.SetTexture(texId);

                    for (int i = 0; i < pcmd.ElemCount; i += 3)
                    {
                        Rlgl.CheckRenderBatchLimit(3);

                        for (int k = 0; k < 3; k++)
                        {
                            ushort index = idxBuffer[(int)pcmd.IdxOffset + i + k];
                            ImDrawVertPtr vertex = vtxBuffer[(int)pcmd.VtxOffset + index];

                            byte r = (byte)((vertex.col >> 0) & 0xFF);
                            byte g = (byte)((vertex.col >> 8) & 0xFF);
                            byte b = (byte)((vertex.col >> 16) & 0xFF);
                            byte a = (byte)((vertex.col >> 24) & 0xFF);

                            Rlgl.Color4ub(r, g, b, a);
                            Rlgl.TexCoord2f(vertex.uv.X, vertex.uv.Y);
                            Rlgl.Vertex2f(vertex.pos.X, vertex.pos.Y);
                        }
                    }

                    Rlgl.End();
                    Rlgl.DrawRenderBatchActive();
                }
            }

            Rlgl.SetTexture(0);
            EndScissorMode();
            Rlgl.EnableBackfaceCulling();
        }

        public void Dispose()
        {
            UnloadTexture(_fontTexture);
            ImGui.DestroyContext(_context);
        }
    }
}
