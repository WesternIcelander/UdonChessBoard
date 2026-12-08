using System;
using UdonSharp;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using SiggiUSTools;
using VRC.SDKBase;

namespace SiggiChessBoard {
    // The daily puzzles' calendar (step 16.13, docs/puzzles.md, Daily puzzles and the calendar): the Puzzle Calendar
    // in the Chess Board UI prefab, a month at a time. Opened by its UI (the Puzzle Controls' Calendar button,
    // _Open) on the puzzle table's player's client only, and shown and hidden by it (_Show: only while asked for,
    // turned to the player's end, hidden under the reset warning). The month and year buttons step through the
    // manifest's daily years; a day button selects its day; Next Direction sets which way Next Puzzle steps (saved in
    // the player's profile); OK plays the selected day (ChessBoardUI._PlayPuzzleDay) and closes the calendar, the only
    // way to set the date. A year's days come from the puzzle source (RequestDailyYear), or from the UI when it has
    // them already. Holds no game state and no synced fields.
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class ChessPuzzleCalendar : UdonSharpBehaviour {
        // The UI this calendar belongs to (its parent in the prefab), which opens and shows it, plays the day chosen
        // and gives the board, the profile and the puzzle source.
        public ChessBoardUI ui;
        [Tooltip("The chess system's shared I18n (the Chess Language object), for the calendar's text. Left empty: the "
            + "I18n sanity check fills it in on build and before Play Mode.")]
        public I18n i18n;
        // The month and year shown, and their buttons (a step out of the manifest's daily years is greyed out).
        public TextMeshProUGUI monthLabel;
        public TextMeshProUGUI yearLabel;
        public Button monthMinusButton;
        public Button monthPlusButton;
        public Button yearMinusButton;
        public Button yearPlusButton;
        // The 42 day buttons, six weeks of seven from Sunday, and their labels: a day outside the month hidden, a day
        // without a puzzle (or of a year whose days haven't arrived yet) greyed out, the selected day's button tinted
        // selectedDayColor.
        public Button[] dayButtons = new Button[0];
        public TextMeshProUGUI[] dayLabels = new TextMeshProUGUI[0];
        public Color selectedDayColor = new Color(0.55f, 0.78f, 1f, 1f);
        // Optional: seven labels over the day columns, Sunday first, given the weekday letters.
        public TextMeshProUGUI[] weekdayLabels = new TextMeshProUGUI[0];
        // The selected day's text, Next Direction's caption and its button (< earlier, > later), and OK.
        public TextMeshProUGUI selectedDayLabel;
        public TextMeshProUGUI directionCaption;
        public Button directionButton;
        public TextMeshProUGUI directionLabel;
        public Button okButton;
        public TextMeshProUGUI okLabel;

        public const int DayButtonCount = 42;
        const float DisabledLabelAlpha = 0.5f;

        // The month shown, and the day selected (selectedYear 0 for none); local to the player.
        [NonSerialized] public int shownYear;
        [NonSerialized] public int shownMonth;
        [NonSerialized] public int selectedYear;
        [NonSerialized] public int selectedMonth;
        [NonSerialized] public int selectedDay;
        // The days of one year (ChessPuzzleSource.yearIds: an id per day, "" for none), the year asked of the source
        // (0 for none), and the manifest's daily years once an answer brought them (dailyFirst > dailyLast before).
        [NonSerialized] public int daysYear;
        [NonSerialized] public string[] dayIds;
        [NonSerialized] public int requestedYear;
        [NonSerialized] public int dailyFirst = 1;
        [NonSerialized] public int dailyLast;
        // For tests: a year's days are only asked for (requestedYear), and the test answers through _TakeYear.
        [NonSerialized] public bool requestsHeld;

        bool initialized;
        Color[] dayColors;
        bool placed;
        Vector3 placedPosition;
        Quaternion placedRotation;
        string[] monthNames = new string[12];
        string[] weekdayLetters = new string[7];
        string textSelectedDay = "";
        string textNextDirection = "";
        string textOk = "";

        void Start() {
            Init();
        }

        // Reads the texts and the day buttons' colours once, whether or not the calendar has been shown yet (it
        // starts hidden, so Start may come late).
        void Init() {
            if (initialized) return;
            initialized = true;
            dayColors = new Color[dayButtons.Length];
            for (int i = 0; i < dayButtons.Length; i++) {
                Image image = Utilities.IsValid(dayButtons[i]) ? dayButtons[i].GetComponent<Image>() : null;
                dayColors[i] = Utilities.IsValid(image) ? image.color : Color.white;
            }
            if (Utilities.IsValid(i18n)) i18n.AddLanguageChangeListener(this);
            LoadTexts();
        }

        public void OnLanguageChange() {
            LoadTexts();
            _Redraw();
        }

        void LoadTexts() {
            ChessUtil._CheckI18n(i18n, "[ChessPuzzleCalendar] " + gameObject.name);
            string[] months = { "january", "february", "march", "april", "may", "june", "july", "august",
                "september", "october", "november", "december" };
            for (int i = 0; i < 12; i++) monthNames[i] = ChessUtil.Text(i18n, "calendar_" + months[i]);
            string[] weekdays = { "sunday", "monday", "tuesday", "wednesday", "thursday", "friday", "saturday" };
            for (int i = 0; i < 7; i++) weekdayLetters[i] = ChessUtil.Text(i18n, "calendar_" + weekdays[i] + "_letter");
            textSelectedDay = ChessUtil.Text(i18n, "calendar_selected_day");
            textNextDirection = ChessUtil.Text(i18n, "calendar_next_direction");
            textOk = ChessUtil.Text(i18n, "calendar_ok");
        }

        // ---- Opening and showing (by the UI) ----

        // The calendar opens (the Calendar button): on the month of the day being played (the UI's daily date, else
        // the board's daily puzzle's, else the last daily played), that day selected; with none, on the newest month
        // of the daily years with nothing selected. Its year's days are asked for unless known.
        public void _Open() {
            Init();
            int year;
            int month;
            int day;
            if (ChessPuzzleData._ParseDate(OpeningDate(), out year, out month, out day)) {
                selectedYear = year;
                selectedMonth = month;
                selectedDay = day;
            } else {
                selectedYear = 0;
                selectedMonth = 0;
                selectedDay = 0;
                year = LastYear();
                DateTime now = DateTime.UtcNow;
                month = year == now.Year ? now.Month : 12;
            }
            ShowMonth(year, month);
        }

        string OpeningDate() {
            if (!Utilities.IsValid(ui)) return "";
            if (ui.puzzleDailyDate.Length != 0) return ui.puzzleDailyDate;
            ChessBoard board = ui.board;
            if (Utilities.IsValid(board) && board.puzzleDate.Length != 0) return board.puzzleDate;
            if (!ui.puzzleProfileReady) return "";
            return ChessPuzzleProfile._LastDaily(Networking.LocalPlayer, ui.puzzleProfilePrefix);
        }

        // Shows or hides the calendar, turned to face end (White's as the prefab places it, turned half round about
        // the UI's origin for Black's, as the reset warning is). Called by the UI whenever it updates its buttons.
        public void _Show(bool shown, int end) {
            Init();
            if (shown) {
                _Place(end);
                _Redraw();
            }
            if (gameObject.activeSelf != shown) gameObject.SetActive(shown);
        }

        // Stands the calendar as the prefab places it for White's end, or turned half way about the UI's origin (its
        // parent's) for Black's.
        public void _Place(int end) {
            Transform calendar = transform;
            if (!placed) {
                placed = true;
                placedPosition = calendar.localPosition;
                placedRotation = calendar.localRotation;
            }
            Quaternion turn = end == ChessRules.Black ? Quaternion.Euler(0, 180, 0) : Quaternion.identity;
            calendar.localPosition = turn * placedPosition;
            calendar.localRotation = turn * placedRotation;
        }

        // ---- The buttons ----

        public void _MonthMinus() {
            if (!CanShow(shownYear, shownMonth - 1)) return;
            if (shownMonth == 1) ShowMonth(shownYear - 1, 12);
            else ShowMonth(shownYear, shownMonth - 1);
        }

        public void _MonthPlus() {
            if (!CanShow(shownYear, shownMonth + 1)) return;
            if (shownMonth == 12) ShowMonth(shownYear + 1, 1);
            else ShowMonth(shownYear, shownMonth + 1);
        }

        public void _YearMinus() {
            if (!CanShow(shownYear - 1, shownMonth)) return;
            ShowMonth(shownYear - 1, shownMonth);
        }

        public void _YearPlus() {
            if (!CanShow(shownYear + 1, shownMonth)) return;
            ShowMonth(shownYear + 1, shownMonth);
        }

        // Next Direction: Next Puzzle's direction turned round, saved in the player's profile (once it can be read).
        public void _ToggleDirection() {
            if (!Utilities.IsValid(ui) || !ui.puzzleProfileReady) return;
            int direction = ChessPuzzleProfile._Direction(Networking.LocalPlayer, ui.puzzleProfilePrefix);
            ChessPuzzleProfile._SetDirection(ui.puzzleProfilePrefix, direction == ChessPuzzleProfile.DirectionLater
                ? ChessPuzzleProfile.DirectionEarlier : ChessPuzzleProfile.DirectionLater);
            ui._UpdateButtons();
            _Redraw();
        }

        // OK: the selected day played (the UI closes the calendar). Refused (nothing happens) without a selected day
        // with a puzzle, or where the UI can't play one now.
        public void _OKButton() {
            _PressOk();
        }

        // OK, with the UI's answer (ChessBoard.InputAccepted or InputRejected). Public for tests.
        public int _PressOk() {
            if (!_OkEnabled()) return ChessBoard.InputRejected;
            return ui._PlayPuzzleDay(selectedYear, selectedMonth, selectedDay);
        }

        public bool _OkEnabled() {
            return selectedYear != 0 && _HasPuzzle(selectedYear, selectedMonth, selectedDay) && Utilities.IsValid(ui)
                && ui._CanPlayPuzzleDay();
        }

        // A day button (Day1 to Day42): selects its day, if it's in the month shown and has a puzzle.
        public void _SelectCell(int cell) {
            int day = _CellDay(cell);
            if (day < 1 || !_HasPuzzle(shownYear, shownMonth, day)) return;
            selectedYear = shownYear;
            selectedMonth = shownMonth;
            selectedDay = day;
            _Redraw();
        }

        public void _SetDay1() { _SelectCell(0); }
        public void _SetDay2() { _SelectCell(1); }
        public void _SetDay3() { _SelectCell(2); }
        public void _SetDay4() { _SelectCell(3); }
        public void _SetDay5() { _SelectCell(4); }
        public void _SetDay6() { _SelectCell(5); }
        public void _SetDay7() { _SelectCell(6); }
        public void _SetDay8() { _SelectCell(7); }
        public void _SetDay9() { _SelectCell(8); }
        public void _SetDay10() { _SelectCell(9); }
        public void _SetDay11() { _SelectCell(10); }
        public void _SetDay12() { _SelectCell(11); }
        public void _SetDay13() { _SelectCell(12); }
        public void _SetDay14() { _SelectCell(13); }
        public void _SetDay15() { _SelectCell(14); }
        public void _SetDay16() { _SelectCell(15); }
        public void _SetDay17() { _SelectCell(16); }
        public void _SetDay18() { _SelectCell(17); }
        public void _SetDay19() { _SelectCell(18); }
        public void _SetDay20() { _SelectCell(19); }
        public void _SetDay21() { _SelectCell(20); }
        public void _SetDay22() { _SelectCell(21); }
        public void _SetDay23() { _SelectCell(22); }
        public void _SetDay24() { _SelectCell(23); }
        public void _SetDay25() { _SelectCell(24); }
        public void _SetDay26() { _SelectCell(25); }
        public void _SetDay27() { _SelectCell(26); }
        public void _SetDay28() { _SelectCell(27); }
        public void _SetDay29() { _SelectCell(28); }
        public void _SetDay30() { _SelectCell(29); }
        public void _SetDay31() { _SelectCell(30); }
        public void _SetDay32() { _SelectCell(31); }
        public void _SetDay33() { _SelectCell(32); }
        public void _SetDay34() { _SelectCell(33); }
        public void _SetDay35() { _SelectCell(34); }
        public void _SetDay36() { _SelectCell(35); }
        public void _SetDay37() { _SelectCell(36); }
        public void _SetDay38() { _SelectCell(37); }
        public void _SetDay39() { _SelectCell(38); }
        public void _SetDay40() { _SelectCell(39); }
        public void _SetDay41() { _SelectCell(40); }
        public void _SetDay42() { _SelectCell(41); }

        // ---- The month ----

        // The day of the month shown in cell (0 to 41, Sunday first), 0 for a cell outside the month.
        public int _CellDay(int cell) {
            if (shownYear == 0) return 0;
            int day = cell - ChessPuzzleData._FirstWeekday(shownYear, shownMonth) + 1;
            return day >= 1 && day <= ChessPuzzleData._DaysInMonth(shownYear, shownMonth) ? day : 0;
        }

        // Whether the day has a puzzle, as far as its year's days are known (unknown: no).
        public bool _HasPuzzle(int year, int month, int day) {
            if (!ChessPuzzleData._IsDate(year, month, day)) return false;
            if (daysYear != year || dayIds == null) TakeKnownDays(year);
            if (daysYear != year || dayIds == null) return false;
            int index = ChessPuzzleData._DayIndex(year, month, day);
            return index >= 0 && index < dayIds.Length && dayIds[index].Length != 0;
        }

        // The daily years: the manifest's once known (from an answer here or the UI's), else 2020 to this year.
        public int _FirstYear() {
            if (dailyFirst <= dailyLast) return dailyFirst;
            if (Utilities.IsValid(ui) && ui.puzzleDailyFirst <= ui.puzzleDailyLast) return ui.puzzleDailyFirst;
            return ChessPuzzleSource.FirstDailyYear;
        }

        int LastYear() {
            if (dailyFirst <= dailyLast) return dailyLast;
            if (Utilities.IsValid(ui) && ui.puzzleDailyFirst <= ui.puzzleDailyLast) return ui.puzzleDailyLast;
            return DateTime.UtcNow.Year;
        }

        public int _LastYear() {
            return LastYear();
        }

        // Whether month (0 and 13 meaning the years either side) of year is within the daily years.
        bool CanShow(int year, int month) {
            if (month < 1) {
                year--;
            } else if (month > 12) {
                year++;
            }
            return shownYear != 0 && year >= _FirstYear() && year <= LastYear();
        }

        // Shows month of year (kept within the daily years) and asks for its days unless known.
        void ShowMonth(int year, int month) {
            int first = _FirstYear();
            int last = LastYear();
            if (year < first) year = first;
            if (year > last) year = last;
            shownYear = year;
            shownMonth = month < 1 ? 1 : month > 12 ? 12 : month;
            if (daysYear != year || dayIds == null) TakeKnownDays(year);
            if (daysYear != year || dayIds == null) RequestYear(year);
            _Redraw();
        }

        // The UI's days of year, when it has them.
        void TakeKnownDays(int year) {
            if (!Utilities.IsValid(ui) || ui.puzzleDailyYear != year || ui.puzzleDailyYearIds == null) return;
            daysYear = year;
            dayIds = ui.puzzleDailyYearIds;
        }

        // Asks the puzzle source for year's days (once while the answer is awaited).
        void RequestYear(int year) {
            if (requestedYear == year) return;
            requestedYear = year;
            if (requestsHeld) return;
            ChessPuzzleSource source = Utilities.IsValid(ui) ? ui._PuzzleSource() : null;
            if (!Utilities.IsValid(source)) {
                requestedYear = 0;
                return;
            }
            source.RequestDailyYear(this, year);
        }

        // The puzzle source's answers (ChessPuzzleSource.EventYearReady, EventFailed). A failed year stays greyed.
        public void _OnPuzzleYearReady() {
            ChessPuzzleSource source = Utilities.IsValid(ui) ? ui._PuzzleSource() : null;
            if (!Utilities.IsValid(source)) return;
            NoteManifest(source);
            _TakeYear(source.answerYear, source.yearIds);
        }

        public void _OnPuzzleFailed() {
            ChessPuzzleSource source = Utilities.IsValid(ui) ? ui._PuzzleSource() : null;
            if (Utilities.IsValid(source)) NoteManifest(source);
            requestedYear = 0;
            if (shownYear == 0) return;
            // A year the manifest turned out not to have: the nearest that it has shown instead.
            if (shownYear < _FirstYear() || shownYear > LastYear()) ShowMonth(shownYear, shownMonth);
            else _Redraw();
        }

        public void _OnPuzzleReady() {
        }

        void NoteManifest(ChessPuzzleSource source) {
            if (!source.manifestLoaded) return;
            dailyFirst = source.dailyFirst;
            dailyLast = source.dailyLast;
        }

        // A year's days answered: kept, and the month redrawn if it's that year's (or moved into the manifest's years
        // if it turned out to be outside them). Public for tests.
        public void _TakeYear(int year, string[] ids) {
            if (requestedYear == year) requestedYear = 0;
            if (ids == null) return;
            daysYear = year;
            dayIds = ids;
            if (shownYear == 0) return;
            if (shownYear < _FirstYear() || shownYear > LastYear()) ShowMonth(shownYear, shownMonth);
            else if (shownYear == year) _Redraw();
        }

        // ---- Drawing ----

        // Brings every part up to the month shown, the selection and the UI's state.
        public void _Redraw() {
            Init();
            if (shownYear == 0) return;
            ChessUtil._SetText(monthLabel, monthNames[shownMonth - 1]);
            ChessUtil._SetText(yearLabel, shownYear.ToString());
            SetButton(monthMinusButton, null, CanShow(shownYear, shownMonth - 1));
            SetButton(monthPlusButton, null, CanShow(shownYear, shownMonth + 1));
            SetButton(yearMinusButton, null, CanShow(shownYear - 1, shownMonth));
            SetButton(yearPlusButton, null, CanShow(shownYear + 1, shownMonth));
            for (int i = 0; i < weekdayLabels.Length && i < 7; i++) ChessUtil._SetText(weekdayLabels[i], weekdayLetters[i]);
            for (int i = 0; i < dayButtons.Length; i++) {
                Button button = dayButtons[i];
                if (!Utilities.IsValid(button)) continue;
                int day = _CellDay(i);
                bool shown = day > 0;
                if (button.gameObject.activeSelf != shown) button.gameObject.SetActive(shown);
                if (!shown) continue;
                TextMeshProUGUI label = i < dayLabels.Length ? dayLabels[i] : null;
                ChessUtil._SetText(label, day.ToString());
                SetButton(button, label, _HasPuzzle(shownYear, shownMonth, day));
                Image image = button.GetComponent<Image>();
                if (Utilities.IsValid(image)) {
                    Color color = _IsSelectedCell(i) ? selectedDayColor : dayColors[i];
                    if (image.color != color) image.color = color;
                }
            }
            ChessUtil._SetText(selectedDayLabel, selectedYear == 0 ? ""
                : I18n.Format(textSelectedDay, new string[] {
                    "date", ChessPuzzleData._DateText(selectedYear, selectedMonth, selectedDay) }));
            ChessUtil._SetText(directionCaption, textNextDirection);
            bool profile = Utilities.IsValid(ui) && ui.puzzleProfileReady;
            int direction = profile ? ChessPuzzleProfile._Direction(Networking.LocalPlayer, ui.puzzleProfilePrefix)
                : ChessPuzzleProfile.DirectionEarlier;
            ChessUtil._SetText(directionLabel, direction == ChessPuzzleProfile.DirectionLater ? ">" : "<");
            SetButton(directionButton, directionLabel, profile);
            ChessUtil._SetText(okLabel, textOk);
            SetButton(okButton, okLabel, _OkEnabled());
        }

        // Whether cell shows the selected day.
        public bool _IsSelectedCell(int cell) {
            return selectedYear == shownYear && selectedMonth == shownMonth && selectedDay != 0
                && _CellDay(cell) == selectedDay;
        }

        // A button pressable (interactable, its label opaque) or greyed out (its label at DisabledLabelAlpha); the
        // label is the button's child label when none is given.
        static void SetButton(Button button, TextMeshProUGUI label, bool enabled) {
            if (!Utilities.IsValid(button)) return;
            if (button.interactable != enabled) button.interactable = enabled;
            if (!Utilities.IsValid(label)) label = button.GetComponentInChildren<TextMeshProUGUI>(true);
            if (!Utilities.IsValid(label)) return;
            float alpha = enabled ? 1 : DisabledLabelAlpha;
            if (label.color.a != alpha) {
                Color color = label.color;
                color.a = alpha;
                label.color = color;
            }
        }
    }
}
