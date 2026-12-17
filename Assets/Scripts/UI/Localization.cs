using System;
using System.Collections.Generic;

namespace NutCrown.UI
{
    /// <summary>
    /// Minimal string table. Languages use Latin script so the default TextMeshPro font
    /// covers every glyph. Add a column (and a code in <see cref="Languages"/>) to add one.
    /// Missing keys fall back to English, then to the key itself.
    /// </summary>
    public sealed class Localization
    {
        public static readonly string[] Languages = { "en", "es", "fr", "de", "pt" };
        public static readonly string[] LanguageNames = { "English", "Español", "Français", "Deutsch", "Português" };

        private static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]>
        {
            //                     en                         es                           fr                            de                              pt
            { "play",            new[] { "PLAY", "JUGAR", "JOUER", "SPIELEN", "JOGAR" } },
            { "level",           new[] { "LEVEL", "NIVEL", "NIVEAU", "LEVEL", "NÍVEL" } },
            { "levels",          new[] { "LEVELS", "NIVELES", "NIVEAUX", "LEVEL", "NÍVEIS" } },
            { "select_level",    new[] { "Select Level", "Elige nivel", "Choisir un niveau", "Level wählen", "Escolher nível" } },
            { "settings",        new[] { "Settings", "Ajustes", "Paramètres", "Einstellungen", "Configurações" } },
            { "music",           new[] { "Music", "Música", "Musique", "Musik", "Música" } },
            { "sound",           new[] { "Sound", "Sonido", "Son", "Sound", "Som" } },
            { "vibration",       new[] { "Vibration", "Vibración", "Vibration", "Vibration", "Vibração" } },
            { "language",        new[] { "Language", "Idioma", "Langue", "Sprache", "Idioma" } },
            { "privacy",         new[] { "Privacy Policy", "Privacidad", "Confidentialité", "Datenschutz", "Privacidade" } },
            { "terms",           new[] { "Terms & Conditions", "Términos", "Conditions", "Bedingungen", "Termos" } },
            { "daily_reward",    new[] { "Daily Reward", "Premio diario", "Cadeau du jour", "Tagesbonus", "Prêmio diário" } },
            { "daily_challenge", new[] { "Daily Challenge", "Reto diario", "Défi du jour", "Tagesrätsel", "Desafio diário" } },
            { "claim",           new[] { "CLAIM", "RECLAMAR", "RÉCUPÉRER", "ABHOLEN", "RESGATAR" } },
            { "claimed",         new[] { "Come back tomorrow!", "¡Vuelve mañana!", "Reviens demain !", "Komm morgen wieder!", "Volte amanhã!" } },
            { "day",             new[] { "Day", "Día", "Jour", "Tag", "Dia" } },
            { "moves",           new[] { "Moves", "Movimientos", "Coups", "Züge", "Jogadas" } },
            { "undo",            new[] { "Undo", "Deshacer", "Annuler", "Zurück", "Desfazer" } },
            { "hint",            new[] { "Hint", "Pista", "Indice", "Tipp", "Dica" } },
            { "restart",         new[] { "Restart", "Reiniciar", "Recommencer", "Neustart", "Reiniciar" } },
            { "free",            new[] { "FREE", "GRATIS", "GRATUIT", "GRATIS", "GRÁTIS" } },
            { "level_cleared",   new[] { "LEVEL CLEARED!", "¡NIVEL SUPERADO!", "NIVEAU RÉUSSI !", "LEVEL GESCHAFFT!", "NÍVEL CONCLUÍDO!" } },
            { "continue",        new[] { "CONTINUE", "CONTINUAR", "CONTINUER", "WEITER", "CONTINUAR" } },
            { "double_coins",    new[] { "x2 COINS", "x2 MONEDAS", "x2 PIÈCES", "x2 MÜNZEN", "x2 MOEDAS" } },
            { "coins_earned",    new[] { "Coins earned", "Monedas ganadas", "Pièces gagnées", "Münzen verdient", "Moedas ganhas" } },
            { "no_moves",        new[] { "NO MOVES LEFT", "SIN MOVIMIENTOS", "PLUS DE COUPS", "KEINE ZÜGE MEHR", "SEM JOGADAS" } },
            { "no_moves_body",   new[] { "The nuts are stuck. Try again or use a hint!", "Las tuercas están atascadas. ¡Reintenta o usa una pista!", "Les écrous sont bloqués. Réessaie ou utilise un indice !", "Die Muttern stecken fest. Nochmal oder Tipp nutzen!", "As porcas travaram. Tente de novo ou use uma dica!" } },
            { "game_over",       new[] { "GAME OVER", "FIN DEL JUEGO", "PARTIE TERMINÉE", "SPIEL VORBEI", "FIM DE JOGO" } },
            { "game_over_body",  new[] { "No moves can solve this anymore. Undo a move or restart!", "Ya no hay solución. ¡Deshaz un movimiento o reinicia!", "Plus de solution possible. Annule un coup ou recommence !", "Keine Lösung mehr möglich. Zug zurücknehmen oder neu starten!", "Não há mais solução. Desfaça uma jogada ou reinicie!" } },
            { "retry",           new[] { "RETRY", "REINTENTAR", "RÉESSAYER", "NOCHMAL", "TENTAR DE NOVO" } },
            { "use_hint",        new[] { "USE HINT", "USAR PISTA", "INDICE", "TIPP NUTZEN", "USAR DICA" } },
            { "menu",            new[] { "MENU", "MENÚ", "MENU", "MENÜ", "MENU" } },
            { "not_enough",      new[] { "Not enough coins", "Monedas insuficientes", "Pas assez de pièces", "Nicht genug Münzen", "Moedas insuficientes" } },
            { "no_hint",         new[] { "No hint available", "No hay pistas", "Aucun indice", "Kein Tipp verfügbar", "Sem dica disponível" } },
            { "colors_match",    new[] { "Colors must match!", "¡Los colores deben coincidir!", "Les couleurs doivent correspondre !", "Farben müssen passen!", "As cores devem combinar!" } },
            { "bolt_full",       new[] { "That bolt is full", "Ese tornillo está lleno", "Ce boulon est plein", "Diese Schraube ist voll", "Esse parafuso está cheio" } },
            { "free_coins",      new[] { "Free Coins", "Monedas gratis", "Pièces gratuites", "Gratis-Münzen", "Moedas grátis" } },
            { "ad_unavailable",  new[] { "No ad available right now", "No hay anuncios ahora", "Aucune pub disponible", "Gerade keine Werbung", "Nenhum anúncio agora" } },
            { "challenge_ends",  new[] { "Ends in", "Termina en", "Fin dans", "Endet in", "Termina em" } },
            { "challenge_next",  new[] { "New in", "Nuevo en", "Nouveau dans", "Neu in", "Novo em" } },
            { "gems",            new[] { "Gems", "Gemas", "Gemmes", "Edelsteine", "Gemas" } },
            { "lives",           new[] { "LIVES", "VIDAS", "VIES", "LEBEN", "VIDAS" } },
            { "lives_full",      new[] { "Full", "Llenas", "Plein", "Voll", "Cheio" } },
            { "no_lives",        new[] { "OUT OF LIVES", "SIN VIDAS", "PLUS DE VIES", "KEINE LEBEN", "SEM VIDAS" } },
            { "next_life",       new[] { "Next life in", "Próxima vida en", "Vie suivante dans", "Nächstes Leben in", "Próxima vida em" } },
            { "lives_info",      new[] { "A life comes back every hour (max 9). You lose one at Game Over.", "Recuperas una vida cada hora (máx. 9). Pierdes una al perder.", "Une vie revient chaque heure (max 9). Tu en perds une en cas d'échec.", "Jede Stunde kommt ein Leben zurück (max. 9). Bei Spielende verlierst du eins.", "Uma vida volta a cada hora (máx. 9). Você perde uma no fim de jogo." } },
            { "refill",          new[] { "REFILL", "RECARGAR", "REMPLIR", "AUFFÜLLEN", "RECARREGAR" } },
            { "life_ad",         new[] { "+1 LIFE", "+1 VIDA", "+1 VIE", "+1 LEBEN", "+1 VIDA" } },
            { "not_enough_gems", new[] { "Not enough gems", "No tienes suficientes gemas", "Pas assez de gemmes", "Nicht genug Edelsteine", "Gemas insuficientes" } },
            { "life_lost",       new[] { "-1 life", "-1 vida", "-1 vie", "-1 Leben", "-1 vida" } },
            { "lives_refilled",  new[] { "Lives refilled!", "¡Vidas recargadas!", "Vies remplies !", "Leben aufgefüllt!", "Vidas recarregadas!" } },
            { "chest_opened",    new[] { "TREASURE CHEST!", "¡COFRE DEL TESORO!", "COFFRE AU TRÉSOR !", "SCHATZTRUHE!", "BAÚ DO TESOURO!" } },
            { "achievements",    new[] { "ACHIEVEMENTS", "LOGROS", "SUCCÈS", "ERFOLGE", "CONQUISTAS" } },
            { "achievement_unlocked", new[] { "Achievement unlocked:", "Logro desbloqueado:", "Succès débloqué :", "Erfolg freigeschaltet:", "Conquista desbloqueada:" } },
            { "ach_levels",      new[] { "Complete {0} levels", "Completa {0} niveles", "Termine {0} niveaux", "Schaffe {0} Level", "Complete {0} níveis" } },
            { "ach_stars",       new[] { "Collect {0} stars", "Consigue {0} estrellas", "Gagne {0} étoiles", "Sammle {0} Sterne", "Ganhe {0} estrelas" } },
            { "ach_perfect",     new[] { "3 stars on {0} levels", "3 estrellas en {0} niveles", "3 étoiles sur {0} niveaux", "3 Sterne in {0} Leveln", "3 estrelas em {0} níveis" } },
            { "ach_streak",      new[] { "{0}-day login streak", "Racha de {0} días", "Série de {0} jours", "{0} Tage in Folge", "Sequência de {0} dias" } },
            { "ach_first_level", new[] { "Complete your first level", "Completa tu primer nivel", "Termine ton premier niveau", "Schaffe dein erstes Level", "Complete seu primeiro nível" } },
            { "ach_challenge",   new[] { "Win a Daily Challenge", "Gana un reto diario", "Gagne un défi du jour", "Gewinne ein Tagesrätsel", "Vença um desafio diário" } },
            { "trophies",        new[] { "Trophies", "Trofeos", "Trophées", "Trophäen", "Troféus" } },
            { "press_back",      new[] { "Press back again to exit", "Pulsa atrás otra vez para salir", "Appuie encore pour quitter", "Nochmal drücken zum Beenden", "Toque voltar de novo para sair" } },
            { "loading",         new[] { "Loading...", "Cargando...", "Chargement...", "Lädt...", "Carregando..." } },
            { "all_complete",    new[] { "All levels complete! More coming soon.", "¡Todos los niveles completos!", "Tous les niveaux terminés !", "Alle Level geschafft!", "Todos os níveis concluídos!" } },
            { "challenge_done",  new[] { "Challenge complete! New one tomorrow.", "¡Reto completado!", "Défi terminé !", "Rätsel geschafft!", "Desafio concluído!" } },
            { "locked",          new[] { "Finish level {0} first", "Completa el nivel {0} primero", "Termine le niveau {0} d'abord", "Schaffe zuerst Level {0}", "Conclua o nível {0} primeiro" } },
            { "close",           new[] { "CLOSE", "CERRAR", "FERMER", "SCHLIESSEN", "FECHAR" } },
            { "tut_1",           new[] { "Tap a bolt to lift its top nut", "Toca un tornillo para levantar su tuerca", "Touche un boulon pour soulever l'écrou", "Tippe eine Schraube an, um die Mutter anzuheben", "Toque um parafuso para levantar a porca" } },
            { "tut_2",           new[] { "Now tap the glowing bolt to screw it on", "Ahora toca el tornillo brillante", "Touche maintenant le boulon lumineux", "Tippe jetzt die leuchtende Schraube an", "Agora toque o parafuso brilhante" } },
            { "tut_3",           new[] { "Nuts only stack on the same color", "Solo se apilan tuercas del mismo color", "Les écrous s'empilent sur la même couleur", "Muttern nur auf gleicher Farbe stapeln", "Porcas só empilham na mesma cor" } },
            { "tut_4",           new[] { "Empty bolts accept any color", "Los tornillos vacíos aceptan cualquier color", "Un boulon vide accepte toute couleur", "Leere Schrauben nehmen jede Farbe", "Parafusos vazios aceitam qualquer cor" } },
            { "tut_5",           new[] { "Made a mistake? Tap Undo", "¿Un error? Toca Deshacer", "Une erreur ? Touche Annuler", "Fehler? Tippe auf Zurück", "Errou? Toque em Desfazer" } },
            { "tut_6",           new[] { "Stuck? The Hint button shows the next move", "¿Atascado? La pista muestra el siguiente paso", "Bloqué ? L'indice montre le coup suivant", "Fest? Der Tipp zeigt den nächsten Zug", "Travado? A dica mostra a próxima jogada" } },
            { "tut_drag",        new[] { "Tip: you can also drag nuts", "Consejo: también puedes arrastrar", "Astuce : tu peux aussi glisser", "Tipp: Du kannst Muttern auch ziehen", "Dica: você também pode arrastar" } },
            { "goal",            new[] { "Sort every color onto its own bolt!", "¡Ordena cada color en su tornillo!", "Range chaque couleur sur son boulon !", "Sortiere jede Farbe auf eine Schraube!", "Separe cada cor em seu parafuso!" } },
            { "best",            new[] { "3 stars: {0} moves", "3 estrellas: {0}", "3 étoiles : {0}", "3 Sterne: {0}", "3 estrelas: {0}" } },
            { "test_ad",         new[] { "TEST AD (simulated)", "ANUNCIO DE PRUEBA", "PUB DE TEST", "TESTWERBUNG", "ANÚNCIO TESTE" } },
            { "reward_in",       new[] { "Reward in {0}s", "Premio en {0}s", "Récompense dans {0}s", "Belohnung in {0}s", "Prêmio em {0}s" } },
            { "skip",            new[] { "SKIP", "SALTAR", "PASSER", "ÜBERSPRINGEN", "PULAR" } },
            { "version",         new[] { "Version", "Versión", "Version", "Version", "Versão" } },
        };

        private int _index;

        public string Code => Languages[_index];
        public string DisplayName => LanguageNames[_index];

        public event Action Changed;

        public Localization(string code)
        {
            SetLanguage(code);
        }

        public void SetLanguage(string code)
        {
            int idx = Array.IndexOf(Languages, code);
            _index = idx < 0 ? 0 : idx;
            Changed?.Invoke();
        }

        public string Cycle(int direction)
        {
            _index = (_index + direction + Languages.Length) % Languages.Length;
            Changed?.Invoke();
            return Code;
        }

        public string Get(string key)
        {
            if (!Table.TryGetValue(key, out string[] row)) return key;
            string s = _index < row.Length ? row[_index] : null;
            return string.IsNullOrEmpty(s) ? row[0] : s;
        }

        public string Format(string key, params object[] args) => string.Format(Get(key), args);
    }
}
