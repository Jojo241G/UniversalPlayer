using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Windows;


namespace UniversalPlayer.Core
{
    
        public static class MouseHelper
        {
            // On importe la fonction native de Windows (user32.dll)
            [DllImport("user32.dll")]
            [return: MarshalAs(UnmanagedType.Bool)]
            private static extern bool GetCursorPos(out POINT lpPoint);

            // Structure pour stocker X et Y (format Windows)
            [StructLayout(LayoutKind.Sequential)]
            public struct POINT
            {
                public int X;
                public int Y;
            }

            // Notre méthode facile à utiliser
            public static Point GetMousePosition()
            {
                if (GetCursorPos(out POINT lpPoint))
                {
                    // Retourne la position globale sur l'écran
                    return new Point(lpPoint.X, lpPoint.Y);
                }
                return new Point(0, 0);
            }
        }
}
