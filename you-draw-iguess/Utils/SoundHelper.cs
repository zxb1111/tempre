using System;
using System.Media;

namespace YouDrawIGuess.Utils
{
    public static class SoundHelper
    {
        public static void PlayCorrect()
        {
            try
            {
                // 模拟叮咚声：先低后高
                Console.Beep(800, 150);
                Console.Beep(1200, 200);

                // 如果后续有真实音频，可替换为：
                // using (var player = new SoundPlayer(@"Resources\dingdong.wav")) { player.Play(); }
            }
            catch { }
        }

        public static void PlayTimeout()
        {
            try
            {
                // 模拟嘟——超时警告音：低沉长音
                Console.Beep(400, 800);
            }
            catch { }
        }
    }
}