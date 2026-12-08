using System.Collections;
using CapitalBuilder.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static CapitalBuilder.UI.CapitalTheme;

namespace CapitalBuilder.UI
{
    public sealed class CapitalMenu : MonoBehaviour
    {
        enum Page { Home, Archive, Profile, Settings, Codes }

        Canvas canvas;
        AudioSource speaker;
        AudioClip clickTone;
        bool sound;
        public static bool MotionEnabled { get; private set; }
        public static bool CityMotion => MotionEnabled;
        RectTransform stage;
        CanvasGroup pageGroup, modal;
        CapitalButton first, returnFocus;
        Coroutine pageTransition;
        Page page;
        PortfolioSession session;
        EarningsScreen game;
        double lastGameFrame;
        bool suspended;
        bool compact, moving;
        int selected, width, height;
        float W => compact ? 600 : 1200;
        float H => compact ? 940 : 675;
        float Margin => compact ? 34 : 50;
        float Inner => W - 2 * Margin;
        const string MotionKey = "CapitalBuilder.Settings.Motion";
        const string AudioKey = "CapitalBuilder.Settings.Audio";
        const string VolumeKey="CapitalBuilder.Settings.Volume",ResolutionKey="CapitalBuilder.Settings.Width",FullscreenKey="CapitalBuilder.Settings.Fullscreen";
        static readonly int[] Widths={1280,1600,1920,2560};
        void SetDisplay(int w,bool full)
        {
            PlayerPrefs.SetInt(ResolutionKey,w);PlayerPrefs.SetInt(FullscreenKey,full?1:0);PlayerPrefs.Save();
            Screen.SetResolution(w,w*9/16,full?FullScreenMode.FullScreenWindow:FullScreenMode.Windowed);
        }
        static readonly TextAlignmentOptions Right = TextAlignmentOptions.MidlineRight;

        static string Number(int index) => (index + 1).ToString("00");

        void Start()
        {
            canvas = new GameObject("Capital Builder • Интерфейс", typeof(RectTransform),
                typeof(Canvas), typeof(GraphicRaycaster)).GetComponent<Canvas>();
            canvas.transform.SetParent(transform, false);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            if (!EventSystem.current)
            {
                var events = new GameObject("Навигация", typeof(EventSystem), typeof(StandaloneInputModule));
                events.transform.SetParent(transform, false);
            }
            var field = Box(canvas.transform, "Бумага", 0, 0, 1, 1);
            Stretch(field);
            MotionEnabled = PlayerPrefs.GetInt(MotionKey, 1) == 1;
            sound = PlayerPrefs.GetInt(AudioKey, 1) == 1;
            speaker = gameObject.AddComponent<AudioSource>();
            speaker.playOnAwake = false;
            speaker.volume=Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey,.75f));
            if(PlayerPrefs.HasKey(ResolutionKey))
                SetDisplay(PlayerPrefs.GetInt(ResolutionKey,1920),PlayerPrefs.GetInt(FullscreenKey)==1);
            var samples = new float[4096];
            for (int n=0; n<samples.Length; n++)
            {
                float t = n/44100f;
                samples[n] = .14f * Mathf.Min(1,n/90f) * Mathf.Exp(-60*t)
                    * (Mathf.Sin(t*3267)+.4f*Mathf.Sin(t*4900));
            }
            clickTone = AudioClip.Create("Стеклянная клавиша",samples.Length,1,44100,false);
            clickTone.SetData(samples,0);
            var background = field.gameObject.AddComponent<Image>();
            background.color = Panel;
            background.raycastTarget = false;
            stage = Box(canvas.transform, "Макет", 0, 0, 1, 1);
            stage.anchorMin = stage.anchorMax = stage.pivot = Vector2.one * .5f;
            Size();
            Draw();
            pageTransition = StartCoroutine(Enter());
        }

        void OnDestroy()
        {
            session?.Flush();
            game?.Detach();
            if (clickTone) Destroy(clickTone);
        }

        void OnApplicationQuit() => session?.Flush();
        void OnDisable() => session?.Flush();

        void OnApplicationFocus(bool focused)
        {
            lastGameFrame = Time.unscaledTimeAsDouble;
            if (!focused) session?.Flush();
        }

        void OnApplicationPause(bool paused)
        {
            suspended = paused;
            lastGameFrame = Time.unscaledTimeAsDouble;
            if (paused) session?.Flush();
        }

        void TickGame()
        {
            double now = Time.unscaledTimeAsDouble;
            if (session != null && page == Page.Profile && !moving && !suspended && Application.isFocused)
                session.Advance((decimal)(now - lastGameFrame));
            lastGameFrame = now;
        }

        void Size()
        {
            width = Screen.width; height = Screen.height;
            compact = width < height * 1.15f;
            canvas.scaleFactor = Mathf.Max(.01f, Mathf.Min(width / W, height / H));
            stage.sizeDelta = new Vector2(W, H);
        }

        void Update()
        {
            if (!stage) return;
            TickGame();
            game?.Refresh();
            if (width != Screen.width || height != Screen.height)
            {
                bool previous = compact;
                Size();
                if (previous != compact)
                {
                    if (pageTransition != null) StopCoroutine(pageTransition);
                    bool hadModal = modal;
                    if (modal) CloseModal();
                    Draw();
                    moving = false;
                    if (hadModal) ConfirmDelete(); else Focus(first);
                }
            }
            if (moving || !Input.GetKeyDown(KeyCode.Escape)) return;
            if (modal) CloseModal();
            else if (page != Page.Home) Navigate(page == Page.Profile ? Page.Archive : Page.Home);
        }

        void Navigate(Page destination)
        {
            if (moving || modal) return;
            if (page == Page.Profile)
            {
                TickGame();
                session.Flush();
            }
            pageTransition = StartCoroutine(Change(destination));
        }

        IEnumerator Change(Page destination)
        {
            moving = true;
            pageGroup.interactable = pageGroup.blocksRaycasts = false;
            yield return Fade(pageGroup, 1, 0, .14f);
            page = destination;
            if (destination != Page.Profile) session = null;
            Draw();
            yield return Enter();
        }

        IEnumerator Enter()
        {
            moving = true;
            pageGroup.interactable = pageGroup.blocksRaycasts = false;
            yield return Fade(pageGroup, 0, 1, .34f);
            pageGroup.interactable = pageGroup.blocksRaycasts = true;
            moving = false;
            Focus(first);
        }

        static IEnumerator Fade(CanvasGroup group, float from, float to, float duration)
        {
            var r = (RectTransform)group.transform;
            for (float t = 0; MotionEnabled && t < duration; t += Time.unscaledDeltaTime)
            {
                group.alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0, 1, t / duration));
                r.anchoredPosition = new Vector2(0, -8 * (1 - group.alpha));
                yield return null;
            }
            group.alpha = to;
            r.anchoredPosition = new Vector2(0, -8 * (1 - to));
        }

        static void Focus(CapitalButton button)
        {
            if (button && EventSystem.current) EventSystem.current.SetSelectedGameObject(button.gameObject);
        }

        void Draw()
        {
            game?.Detach();
            game = null;
            if (pageGroup)
            {
                pageGroup.gameObject.SetActive(false);
                Destroy(pageGroup.gameObject);
            }
            first = null;
            var root = Box(stage, page.ToString(), 0, 0, W, H);
            pageGroup = root.gameObject.AddComponent<CanvasGroup>();
            if (page == Page.Profile)
            {
                Profile(root);
                return;
            }
            IconTile(root, Motif.Brand, Margin, 27, 38, Ink, Jade);
            Label(root, "Capital Builder", Margin + 52, 27, 245, 38, 22, Ink, true);
            float headerRight = W - Margin - (page == Page.Home ? 42 : 0);
            Label(root, "Финансовый магнат", headerRight - 245, 27, 245, 38, 16, Muted, false, Right);
            Rule(root, Margin, 87, Inner, Border);
            switch (page)
            {
                case Page.Home: Home(root); break;
                case Page.Archive: Archive(root); break;
                case Page.Settings: Settings(root); break;
                case Page.Codes: Codes(root); break;
            }
        }

        static void Tag(Transform parent, string text, float x, float y, float w, Color tint,
            TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft)
            => Label(parent, text, x, y, w, 26, 13, tint, false, align, 12);

        void Home(RectTransform root)
        {
            var face=Surface(root,"Коды",W-Margin-34,29,34,34,Panel,Panel,Panel,8);
            var codes=face.gameObject.AddComponent<CapitalButton>();
            codes.Configure(face,Panel,Panel,Panel,Muted);
            Label(face.transform,"···",0,0,34,34,19,Muted,true,TextAlignmentOptions.Midline);
            codes.onClick.AddListener(()=>{Click();Navigate(Page.Codes);});
            float left = compact ? Margin : 76, top = compact ? 126 : 181;
            Tag(root, "ЭКОНОМИЧЕСКИЙ СИМУЛЯТОР", left+2, top, 400, Forest);
            Label(root, "Capital", left-3, top+38, 480, 98, 86, Ink, true);
            Label(root, "Builder", left-3, top+124, 480, 98, 86, Forest, true);
            SlotCount(root, left+2, top+249);

            float w = compact ? Inner : 494;
            var menu = CardPanel(root, "Главное меню", compact ? Margin : W-Margin-w,
                compact ? 471 : 156, w, 377);
            Label(menu, "Главное меню", 32, 23, w-64, 51, 30, Ink, true);
            Rule(menu, 32, 86, w-64, Border);
            first = Action(menu,"Играть",32,109,w-64,76,Motif.Arrow,true,() => Navigate(Page.Archive));
            Action(menu,"Настройки",32,199,w-64,60,Motif.Settings,false,() => Navigate(Page.Settings));
            Action(menu,"Выход",32,273,w-64,60,Motif.Exit,false,Quit);
        }

        void Codes(RectTransform root)
        {
            const float w=510;
            var card=CardPanel(root,"Ввод кода",(W-w)/2,(H-410)/2,w,410);
            Label(card,"Игровой код",24,15,w-48,46,28,Ink,true);
            var input=TextInput(card,"Код","",24,72,w-48);
            Label(card,"Выберите портфель для активации:",24,125,w-48,34,17,Ink);
            var reward=GoldCardImage(card,18,240,154);
            reward.gameObject.SetActive(false);
            var result=Label(card,"",177,251,313,72,17,Forest,true);
            for(int i=0;i<CapitalSave.Slots;i++)
            {
                int slot=i;
                bool available=CapitalSave.TryPreview(slot,out var save);
                var caption=available ? save?.name??"Новый портфель" : "Недоступен";
                if(save?.goldCard==true)caption="Золотая карта";
                var slotLabel=Label(card,caption,24+i*156,212,148,23,14,Muted,false,TextAlignmentOptions.Midline);
                var button=Action(card,"Слот "+Number(slot),24+i*156,166,148,42,Motif.Arrow,false,()=>
                {
                    bool issued=PortfolioSession.RedeemCode(slot,input.text,out string message);
                    reward.gameObject.SetActive(issued);
                    if(issued)
                    {
                        input.text="";
                        slotLabel.text="Золотая карта";
                        if(sound)speaker.PlayOneShot(Resources.Load<AudioClip>("CapitalGoldChime"));
                        result.color=Forest;
                    }
                    else result.color=Ink;
                    result.text=message;
                });
                button.interactable=available;
            }
            first=Action(card,"Назад",24,346,163,43,Motif.Back,false,()=>Navigate(Page.Home));
        }

        static void SlotCount(Transform parent, float x, float y)
        {
            int count = 0;
            for (int i = 0; i < CapitalSave.Slots; i++)
            {
                bool used = CapitalSave.Exists(i);
                if (used) count++;
                var bar = Box(parent,"Индикатор слота",x+i*29,y+11,23,5).gameObject.AddComponent<Image>();
                bar.color = used ? Forest : Border;
                bar.raycastTarget = false;
            }
            Label(parent, "Занято: "+count+" из "+CapitalSave.Slots, x+94, y, 170, 28, 16, Ink);
        }

        void Archive(RectTransform root)
        {
            float x = compact ? Margin : 413, w = W-Margin-x;
            if (compact)
                Label(root,"Выбор сохранения",Margin,114,Inner,65,41,Ink,true);
            else
            {
                Label(root,"Ваши\nсохранения",Margin,148,355,140,46,Ink,true);
                Label(root,"Выберите портфель или начните\nновую игру в свободном слоте.",Margin,305,342,75,18,Ink);
                SlotCount(root, Margin, 408);
            }
            float h = compact ? 180 : 155, start = compact ? 190 : 124;
            for (int i = 0; i < CapitalSave.Slots; i++)
                Card(root,i,x,start+i*(h+15),w,h);
            Action(root,"Назад",Margin,compact ? 806 : 553,172,54,Motif.Back,false,() => Navigate(Page.Home));
        }

        void Card(Transform parent, int i, float x, float y, float w, float h)
        {
            if(!CapitalSave.TryPreview(i,out var save))
            {
                var damaged=CardPanel(parent,"Недоступный портфель",x,y,w,h);
                Label(damaged,"Слот "+Number(i)+" · не удалось загрузить",23,18,w-46,45,24,Ink,true);
                Label(damaged,"Основная и резервная копии не читаются. Данные не перезаписаны.",23,76,w-46,52,16,Muted);
                return;
            }
            bool used = save != null;
            Color a = used ? Ink : Paper, b = used ? Color.Lerp(Ink, Forest, .32f) : Paper;
            var face = Surface(parent,"Слот "+Number(i),x,y,w,h,a,b,used ? b : Border,18);
            var card = face.rectTransform;
            var open = face.gameObject.AddComponent<CapitalButton>();
            open.Configure(face,a,b,used ? b : Border,Forest);
            open.onClick.AddListener(() => { Click(); OpenSlot(i); });
            Color text = used ? Paper : Ink;
            Color detail = used ? Mint : Forest;
            IconTile(card, used ? Motif.Ledger : Motif.Plus, 24, 19, 32, used ? Forest : Mint, used ? Paper : Forest);
            Tag(card,"СЛОТ  "+Number(i),67,23,160,detail);
            Label(card,used ? save.name : "Свободный слот",24,57,w-247,42,26,text,true);
            float ctaW = 174, ctaY = h-65;
            Color ctaColor = used ? Jade : Mint;
            var cta = Surface(card,used ? "Продолжить" : "Новая игра",w-ctaW-22,ctaY,ctaW,44,
                ctaColor,ctaColor,ctaColor,12).rectTransform;
            Label(cta,used ? "Продолжить" : "Новая игра",14,0,131,44,17,used ? Ink : Forest,true);
            CapitalArt.Place(cta,Motif.Arrow,ctaW-32,12,20,20,used ? Ink : Forest);
            if (i==selected) first=open;
            if (!used)
            {
                Label(card,"Доступен для новой игры",24,105,w-243,32,16,Muted);
                return;
            }
            Label(card,save.Money,24,compact ? 105 : 99,180,39,26,Paper,true);
            Label(card,"Месяц "+save.month,compact ? 204 : 221,compact ? 109 : 101,139,32,18,Mint);
            Label(card,"Сохранено: "+save.DateLabel,compact ? 24 : 272,compact ? 141 : 20,280,30,15,Mint);
            CapitalButton remove = null;
            remove = Action(parent,"",x+w-62,y+13,40,40,Motif.Bin,false,() =>
            {
                selected=i; returnFocus=remove; ConfirmDelete();
            });
            remove.name = "Удалить портфель "+Number(i);
        }

        void OpenSlot(int i)
        {
            if (moving || modal) return;
            selected = i;
            session = new PortfolioSession(i);
            Navigate(Page.Profile);
        }

        void Profile(RectTransform root)
        {
            var board = Box(root, "Игровой экран", 0, (H-W*675/1200)/2, 1200, 675);
            board.localScale = Vector3.one*(W/1200);
            game = new EarningsScreen(board, session, () => { TickGame(); Click(); }, () => Navigate(Page.Archive));
            first = game.Back;
        }

        void Settings(RectTransform root)
        {
            float x=compact ? Margin : 446, w=W-Margin-x, y=compact ? 233 : 170;
            Label(root,"Настройки",Margin,compact ? 122 : 154,395,76,47,Ink,true);
            if (!compact)
                Label(root,"Изменения сохраняются\nна этом компьютере.",Margin,249,355,72,19,Ink);
            CapitalButton motion=null, audio=null;
            motion=Action(root,"",x,y,w,90,Motif.Settings,false,() =>
            {
                MotionEnabled=!MotionEnabled;
                PlayerPrefs.SetInt(MotionKey,MotionEnabled ? 1 : 0); PlayerPrefs.Save();
                SetToggle(motion,MotionEnabled);
            });
            audio=Action(root,"",x,y+110,w,90,Motif.Settings,false,() =>
            {
                sound=!sound;
                PlayerPrefs.SetInt(AudioKey,sound ? 1 : 0); PlayerPrefs.Save();
                SetToggle(audio,sound);
                if (sound) Click();
            });
            ToggleLabel(motion,"Анимации интерфейса",w,MotionEnabled);
            ToggleLabel(audio,"Звуки кнопок",w,sound);
            float row=y+215;
            var volume=Action(root,"Громкость",x,row,w,51,Motif.Settings,false,()=>
            {
                speaker.volume=speaker.volume>=.99f?0:Mathf.Min(1,speaker.volume+.25f);
                PlayerPrefs.SetFloat(VolumeKey,speaker.volume);PlayerPrefs.Save();Draw();
            });
            volume.GetComponentInChildren<TextMeshProUGUI>().text=$"Громкость · {speaker.volume:P0}";
            int current=PlayerPrefs.GetInt(ResolutionKey,Screen.width);
            bool full=PlayerPrefs.GetInt(FullscreenKey,Screen.fullScreen?1:0)==1;
            Action(root,$"Размер · {current} × {current*9/16}",x,row+60,w*.55f,52,Motif.Settings,false,()=>
            {int idx=System.Array.IndexOf(Widths,current);SetDisplay(Widths[(idx+1)%Widths.Length],full);Draw();});
            Action(root,full?"На весь экран":"В окне",x+w*.57f,row+60,w*.43f,52,Motif.Settings,false,()=>
            {SetDisplay(current,!full);Draw();});
            first=motion;
            Action(root,"Назад",Margin,compact ? row+128 : 494,180,54,Motif.Back,false,() => Navigate(Page.Home));
        }

        static void ToggleLabel(CapitalButton button,string text,float w,bool enabled)
        {
            button.name=text;
            Label(button.transform,text,24,0,w-160,90,23,Ink,true);
            var state=Label(button.transform,"",w-122,0,96,90,20,Forest,true,Right);
            state.name="Состояние";
            SetToggle(button,enabled);
        }

        static void SetToggle(CapitalButton button,bool enabled)
        {
            var state=button.transform.Find("Состояние").GetComponent<TextMeshProUGUI>();
            state.text=enabled ? "Вкл." : "Выкл.";
            state.color=enabled ? Forest : Muted;
        }

        void Click() { if (sound) speaker.PlayOneShot(clickTone); }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.ExitPlaymode();
#else
            Application.Quit();
#endif
        }

        CapitalButton Action(Transform parent, string title, float x, float y, float w, float h,
            Motif icon, bool primary, UnityEngine.Events.UnityAction click)
        {
            Color a = primary ? Forest : Paper;
            Color b = a;
            Color stroke = primary ? Forest : Border;
            var surface = Surface(parent, title, x, y, w, h, a, b, stroke, 13);
            var button = surface.gameObject.AddComponent<CapitalButton>();
            button.Configure(surface, a, b, stroke, primary ? Ink : Forest);
            Color ink = primary ? Paper : Ink;
            bool leading = icon == Motif.Back;
            if (title.Length > 0) Label(surface.transform, title, leading ? 48 : 22, 0,
                w - 56, h, h >= 62 ? 24 : 18, ink, primary);
            float ix = title.Length == 0 ? (w - 20) / 2 : leading ? 16 : w - 36;
            if (title.Length>0 || w<100)
                CapitalArt.Place(surface.transform, icon, ix, (h - 20) / 2, 20, 20, primary ? Paper : Forest);
            button.onClick.AddListener(Click);
            button.onClick.AddListener(click);
            return button;
        }

        void ConfirmDelete()
        {
            var save=CapitalSave.Read(selected);
            if (moving || modal || save==null) return;
            pageGroup.interactable = pageGroup.blocksRaycasts = false;
            var veil = Box(canvas.transform, "Подтверждение удаления", 0, 0, 1, 1);
            Stretch(veil);
            veil.gameObject.AddComponent<Image>().color = Alpha(Ink, .53f);
            modal = veil.gameObject.AddComponent<CanvasGroup>();
            const float w = 512, h = 308;
            var sheet = CardPanel(veil, "Диалог", 0, 0, w, h);
            sheet.anchorMin = sheet.anchorMax = sheet.pivot = Vector2.one * .5f;
            IconTile(sheet, Motif.Bin, 32, 24, 35, Mint, Forest);
            Tag(sheet, "СЛОТ  " + Number(selected), 80, 29, 350, Forest);
            Label(sheet, "Удалить сохранение?", 32, 72, w - 64, 61, 34, Ink, true);
            Label(sheet, "«" + save.name + "» будет удалён с этого устройства.\nВосстановить его не получится.",
                32, 137, w - 64, 63, 17, Ink);
            Rule(sheet, 32, 216, w - 64, Border);
            var cancel = Action(sheet, "Отмена", 32, 237, 199, 46, Motif.Back, true, CloseModal);
            Action(sheet, "Удалить", 247, 237, 233, 46, Motif.Bin, false, () =>
            {
                CapitalSave.Delete(selected);
                CloseModal();
                Draw();
                Focus(first);
            });
            StartCoroutine(RevealModal(modal));
            Focus(cancel);
        }

        static IEnumerator RevealModal(CanvasGroup group)
        {
            for (float t = 0; group && MotionEnabled && t < .16f; t += Time.unscaledDeltaTime)
            {
                group.alpha = Mathf.SmoothStep(0, 1, t / .16f);
                yield return null;
            }
            if (group) group.alpha = 1;
        }

        void CloseModal()
        {
            modal.gameObject.SetActive(false);
            Destroy(modal.gameObject);
            modal = null;
            pageGroup.interactable = pageGroup.blocksRaycasts = true;
            Focus(returnFocus ? returnFocus : first);
        }
    }
}
