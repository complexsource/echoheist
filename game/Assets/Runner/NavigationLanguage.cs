using UnityEngine;

namespace EchoHeist {
    public sealed partial class RunnerView {
        // Only developer-owned labels enter this lookup. Player names and remote copy stay verbatim.
        SystemLanguage deviceLanguage;
        string LanguageLabel(){
            switch(PlayerPrefs.GetInt("echo.menu.language",0)){
                case 1:return "ENGLISH";
                case 2:return "ESPAÑOL";
                case 3:return "FRANÇAIS";
                default:return "LANGUAGE • AUTO";
            }
        }
        void ChangeLanguage(){
            PlayerPrefs.SetInt("echo.menu.language",(PlayerPrefs.GetInt("echo.menu.language",0)+1)%4);
            PlayerPrefs.Save();
            dispatchIndex=0;nextDispatchRefresh=0;InitDispatches();
        }
        string Nav(string key){
            bool french=deviceLanguage==SystemLanguage.French;
            if(!french && deviceLanguage!=SystemLanguage.Spanish)return key;
            switch(key){
                case "HOME":return french?"ACCUEIL":"INICIO";
                case "BACK":return french?"RETOUR":"VOLVER";
                case "SETTINGS":return french?"RÉGLAGES":"AJUSTES";
                case "VAULTS":return french?"COFFRES":"BÓVEDAS";
                case "VAULT NETWORK":return french?"RÉSEAU DE COFFRES":"RED DE BÓVEDAS";
                case "ACHIEVEMENTS":return french?"SUCCÈS":"LOGROS";
                case "MY ACCOUNT":return french?"MON COMPTE":"MI CUENTA";
                case "HOW TO PLAY":return french?"RÈGLES DU JEU":"CÓMO JUGAR";
                case "PLAY AS A GUEST":return french?"JOUER EN INVITÉ":"JUGAR COMO INVITADO";
                case "CONTINUE":return french?"CONTINUER":"CONTINUAR";
                case "SAVE AND CONTINUE":return french?"ENREGISTRER":"GUARDAR Y SEGUIR";
                case "SAVE":return french?"SAUVER":"GUARDAR";
                case "CANCEL":return french?"ANNULER":"CANCELAR";
                case "CLOSE":return french?"FERMER":"CERRAR";
                case "TOUCH LAYOUT":return french?"COMMANDES":"CONTROLES";
                case "DATA SETTINGS":return french?"MES DONNÉES":"MIS DATOS";
                case "LOCKER":return french?"VESTIAIRE":"VESTUARIO";
                case "CREW":return french?"ÉQUIPE":"EQUIPO";
                case "START HEIST":return french?"JOUER":"JUGAR";
                case "RESUME HEIST":return french?"REPRENDRE":"CONTINUAR";
                case "ENTER VAULT":return french?"ENTRER":"ENTRAR";
                case "DAILY HEIST":return french?"DÉFI DU JOUR":"RETO DIARIO";
                case "START DAILY":return french?"DÉFI DU JOUR":"RETO DIARIO";
                case "START RELAY":return french?"LANCER LE RELAIS":"INICIAR RELEVO";
                case "FIELD INBOX":return french?"MESSAGES":"MENSAJES";
                case "PLAY":return french?"JOUER":"JUGAR";
                case "PRACTICE":return french?"ESSAI":"PRÁCTICA";
                case "CAMPAIGN":return french?"CAMPAGNE":"CAMPAÑA";
                case "GUIDE":return french?"GUIDE":"GUÍA";
                case "NEXT GUIDE":return french?"GUIDE SUIVANT":"SIGUIENTE GUÍA";
                case "MAP":return french?"PLAN":"MAPA";
                case "HINT":return french?"INDICE":"PISTA";
                case "RESTART":return french?"REJOUER":"REINICIAR";
                case "RESUME":return french?"REPRENDRE":"REANUDAR";
                case "NEXT VAULT":return french?"COFFRE SUIVANT":"SIGUIENTE BÓVEDA";
                case "RETURN HOME":return french?"ACCUEIL":"IR AL INICIO";
                case "TRY AGAIN":return french?"RÉESSAYER":"REINTENTAR";
                case "RECORDS":return french?"RECORDS":"RÉCORDS";
                case "CONTRACTS":return french?"CONTRATS":"CONTRATOS";
                case "REWARDS":return french?"GAINS":"PREMIOS";
                case "RECEIPT":return french?"BILAN":"RESUMEN";
                case "SOUND & HAPTICS":return french?"SON ET VIBRATIONS":"SONIDO Y VIBRACIÓN";
                case "Game audio":return french?"Son du jeu":"Sonido del juego";
                case "Haptics":return french?"Vibrations":"Vibración";
                case "Haptics unavailable":return french?"Vibrations indisponibles":"Vibración no disponible";
                case "Fixed joystick":return french?"Manette fixe":"Palanca fija";
                case "Left-handed actions":return french?"Mode gaucher":"Modo zurdo";
                case "Auto-jump assist":return french?"Saut automatique":"Salto automático";
                case "Larger buttons":return french?"Grands boutons":"Botones grandes";
                case "Battery saver  /  30 fps":return french?"Économie  /  30 ips":"Ahorro  /  30 fps";
                case "Reduce effects":return french?"Réduire les effets":"Reducir efectos";
                case "BASICS":return french?"BASES":"BASE";
                case "MASTERY":return french?"MAÎTRISE":"DOMINIO";
                case "CHALLENGES":return french?"DÉFIS":"RETOS";
                case "EVENTS":return french?"DÉFIS":"EVENTOS";
                case "FRIENDS":return french?"AMIS":"AMIGOS";
                case "RACES":return french?"COURSES":"CARRERAS";
                case "RANKS":return french?"RANGS":"RANGOS";
                case "OUTFITS":return french?"TENUES":"TRAJES";
                case "ACCOUNT":return french?"COMPTE":"CUENTA";
                case "INVITE":return french?"INVITER":"INVITAR";
                case "ADD BY ID":return french?"AJOUT PAR ID":"AÑADIR POR ID";
                case "LIVE":return french?"DIRECT":"EN VIVO";
                case "GHOST":return french?"ÉCHO":"ECO";
                case "REFRESH":return french?"ACTUALISER":"ACTUALIZAR";
                case "REMOVE":return french?"RETIRER":"QUITAR";
                case "ACCEPT":return french?"ACCEPTER":"ACEPTAR";
                case "DECLINE":return french?"REFUSER":"RECHAZAR";
                case "Changes save on this device. Difficulty applies to the next heist.":return french?"Réglages enregistrés ici. La difficulté change à la prochaine partie.":"Los ajustes se guardan aquí. La dificultad cambia en la próxima partida.";
                case "Try any vault with unlimited lives or take over a route guide. Your save stays safe.":return french?"Essayez un coffre avec des vies illimitées sans toucher à votre sauvegarde.":"Prueba cualquier bóveda con vidas ilimitadas sin afectar a tu partida.";
                case "Earn stars for escaping, beating the target and taking no damage. Contracts pay 50 credits.":return french?"Gagnez des étoiles pour la fuite, le temps et une course sans dégâts. Chaque contrat vaut 50 crédits.":"Gana estrellas al escapar, superar el tiempo y evitar daños. Cada contrato vale 50 créditos.";
                case "PLAY AS GUEST":return french?"JOUER EN INVITÉ":"JUGAR COMO INVITADO";
                case "PLAY NEXT":return french?"CONTINUER":"SIGUIENTE";
                case "TRY":return french?"ESSAI":"PROBAR";
                case "RECRUIT":return french?"RECRUE":"RECLUTA";
                case "RUNNER":return french?"COUREUR":"CORREDOR";
                case "INFILTRATOR":return french?"INFILTRÉ":"INFILTRADO";
                case "VAULT ACE":return french?"AS DES COFFRES":"AS DE BÓVEDAS";
                case "PHANTOM":return french?"FANTÔME":"FANTASMA";
                case "SPECTER":return french?"SPECTRE":"ESPECTRO";
                case "EASY":return french?"FACILE":"FÁCIL";
                case "5 LIVES":return french?"5 VIES":"5 VIDAS";
                case "CURRENT VAULT":return french?"COFFRE ACTUEL":"BÓVEDA ACTUAL";
                case "INTRODUCTORY":return french?"DÉBUTANT":"INICIAL";
                case "ADVANCED":return french?"AVANCÉ":"AVANZADO";
                case "CLEARED":return french?"TERMINÉ":"COMPLETADA";
                case "AVAILABLE":return "DISPONIBLE";
                case "CRYSTALS":return french?"CRISTAUX":"CRISTALES";
                case "TARGET":return french?"OBJECTIF":"OBJETIVO";
                case "BEST":return french?"RECORD":"RÉCORD";
                case "ROUTE MAP":return french?"PLAN DU PARCOURS":"MAPA DE RUTA";
                case "START":return french?"DÉPART":"INICIO";
                case "EXPERT":return french?"EXPERT":"EXPERTO";
                case "3 LIVES":return french?"3 VIES":"3 VIDAS";
                case "1 LIFE":return french?"1 VIE":"1 VIDA";
                case "UNLIMITED":return french?"ILLIMITÉ":"SIN LÍMITE";
                case "BEST GHOST   /   OFF":return french?"FANTÔME   /   NON":"FANTASMA   /   NO";
                case "BEST GHOST   /   ON":return french?"FANTÔME   /   OUI":"FANTASMA   /   SÍ";
                case "WIDE CAMERA":return french?"VUE LARGE":"VISTA AMPLIA";
                case "STANDARD CAMERA":return french?"VUE NORMALE":"VISTA NORMAL";
                case "SHAKE   /   ON":return french?"SECOUSSES   /   OUI":"SACUDIDAS   /   SÍ";
                case "SHAKE   /   OFF":return french?"SECOUSSES   /   NON":"SACUDIDAS   /   NO";
                case "PAUSED":return french?"PAUSE":"PAUSA";
                case "VAULT CLEAR":return french?"COFFRE OUVERT":"BÓVEDA ABIERTA";
                case "CAMPAIGN CLEAR":return french?"MISSION RÉUSSIE":"CAMPAÑA COMPLETA";
                case "YOUR POSITION":return french?"MA POSITION":"MI POSICIÓN";
                case "FULL ROUTE":return french?"PARCOURS":"RUTA COMPLETA";
                case "PLAY CUSTOM COURSE":return french?"PARCOURS SPÉCIAL":"RUTA ESPECIAL";
                case "RESTORE LOCKER LOOK":return french?"TENUE PERSO":"RESTAURAR TRAJE";
                case "EQUIP FEATURED LOOK":return french?"ESSAYER LA TENUE":"PROBAR TRAJE";
                case "NEXT":return french?"SUIVANT":"SIGUIENTE";
                case "PREVIOUS":return french?"PRÉCÉDENT":"ANTERIOR";
                case "WATCH":return french?"REGARDER":"VER";
                case "TAKE CONTROL":return french?"PRENDRE LA MAIN":"TOMAR EL CONTROL";
                case "REPLAY":return french?"REVOIR":"REPETIR";
                case "SENTINELS":return french?"SENTINELLES":"CENTINELAS";
                case "GUARDED":return french?"PROTÉGÉ":"PROTEGIDO";
                case "MARKED":return french?"CIBLÉ":"MARCADO";
                case "ECHO SHIELD READY":return french?"BOUCLIER PRÊT":"ESCUDO LISTO";
                case "Cast Echo during a warning to bank a shield.":return french?"Lancez Écho à l’alerte pour un bouclier.":"Usa Eco durante el aviso para ganar un escudo.";
                case "Move out of the beam or cast Echo.":return french?"Évitez le rayon ou lancez Écho.":"Sal del rayo o usa Eco.";
                case "Swim outside the pulse or ring a bell.":return french?"Évitez l’onde ou sonnez la cloche.":"Nada fuera del pulso o toca la campana.";
                case "Jump the blast or stay under coolant.":return french?"Sautez ou restez sous le jet.":"Salta o protégete con el refrigerante.";
                case "Leap away or catch the vine.":return french?"Sautez ou attrapez la liane.":"Salta o agarra la liana.";
                case "Change planes or escape your shadow.":return french?"Changez de plan ou fuyez votre ombre.":"Cambia de plano o escapa de tu sombra.";
                default:return key;
            }
        }
    }
}
