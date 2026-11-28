using System;
using UnityEngine;

namespace ShootOut.Preferences
{
    // 씬의 버튼 OnClick에서 비동기 초기화 완료 후 설정 화면을 열 수 있도록 연결한다.
    public sealed class PreferencesMenuButton : MonoBehaviour
    {
        public async void Open()
        {
            try
            {
                await PreferencesBootstrap.OpenAsync();
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
            }
        }
    }
}
