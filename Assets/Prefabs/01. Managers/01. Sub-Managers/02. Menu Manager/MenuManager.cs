using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Antes los managers Menu / Input / Audio heredaban BaseManager<CharacterManager>: compartian UN solo //
// singleton y, segun el orden de los Awake, el Character Manager destruia al Menu Manager (MenuManager NULL) //
public class MenuManager : BaseManager<MenuManager>
{
    #region    Variables
        #region    Menu
            [SerializeField] private BaseMenuType[] _BaseMenuType;
            private BaseMenuType[] I_Ctm_Memt_A1_Menus;
            private BaseMenuType O_Ctm_Memt_Current;
            public BaseMenuType CurrentMenu => O_Ctm_Memt_Current;
        #endregion Menu
    #endregion Variables
    #region    Methods
        #region    Unity Methods
            protected override void Awake()
            {
                // Singleton Operations //
                    base.Awake();
                // Variables //
                    I_Ctm_Memt_A1_Menus = _BaseMenuType;            }

        #endregion Unity Methods
        #region    Override Methods
            #pragma warning disable CS1998
            public async override void OnStartUp()
            #pragma warning restore CS1998
            {
                // Resume Base //
                    base.OnStartUp();
                // Any Scene Behaviour //
                    this.gameObject.GetComponent<Canvas>().worldCamera = Object.FindFirstObjectByType<Camera>();
                // Specific Scene Behaviour //
                    switch (SceneManager.GetActiveScene().buildIndex) 
                    {
                        case 2: // Level //
                            // Transfer Map Bounds //
                        break;
                    }
            }
            public override void OnFixedUpdate(float Flt_FixedDT)
            {
                // Resume Base //
                    base.OnFixedUpdate(Flt_FixedDT);
                // Screen Resiza //
                    
            }
            public override void OnUpdate(float Flt_DT)
            {
                // Resume Base //
                    base.OnFixedUpdate(Flt_DT);
                // Screen Resiza //
                    if (O_Ctm_Memt_Current != null && O_Ctm_Memt_Current.MenuName == "HUD") ((MenuTypeHUD) O_Ctm_Memt_Current).OnUpdate(Flt_DT);
            }
        #endregion Override Methods
        #region    Custom Methods
            public BaseMenuType GetMenuReference(string Str_MenuName)
            {
                foreach (BaseMenuType Ctm_Memt_Menu in I_Ctm_Memt_A1_Menus)
                {
                    if (Ctm_Memt_Menu == null) continue; // menu destruido //
                    if (Ctm_Memt_Menu.MenuName == Str_MenuName) return Ctm_Memt_Menu;
                }
                return null;
            }
            public void OpenMenu(string Str_MenuName)
            {
                foreach (BaseMenuType Ctm_Memt_Menu in I_Ctm_Memt_A1_Menus)
                {
                    if (Ctm_Memt_Menu == null) continue; // menu destruido //
                    if (Ctm_Memt_Menu.MenuName == Str_MenuName) OpenMenu(Ctm_Memt_Menu);
                    else if (Ctm_Memt_Menu.IsOpen)              CloseMenu(Ctm_Memt_Menu);
                }
            }
            public void OpenMenu(BaseMenuType Ctm_MEmt_Menu)
            {

                foreach (BaseMenuType Ctm_Memt_MenuToClose in I_Ctm_Memt_A1_Menus)
                {
                    if (Ctm_Memt_MenuToClose != null) CloseMenu(Ctm_Memt_MenuToClose);
                }
                if (Ctm_MEmt_Menu == null) return;
                Ctm_MEmt_Menu.Open();
                O_Ctm_Memt_Current = Ctm_MEmt_Menu;
            }
            public void CloseMenu(BaseMenuType Ctm_MEmt_Menu)
            {
                if (Ctm_MEmt_Menu == null) return;
                Ctm_MEmt_Menu.Close();
            }
            public void QuitGame()
            {  
                #if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
                    return;
                #endif
                #pragma warning disable CS0162
                    Application.Quit();
                #pragma warning restore CS0162
            }
            public void SwitchScene(int Int_Index)
            {
                SceneManager.LoadScene(Int_Index);
            }
        #endregion Custom Methods
    #endregion Methods
}