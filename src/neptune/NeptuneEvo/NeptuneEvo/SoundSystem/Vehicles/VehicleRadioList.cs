using System;
using System.Collections.Generic;
using System.Linq;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Handles;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace NeptuneEvo.SoundSystem.Vehicles;

public class VehicleRadioList
{
	public static List<VehicleRadioItem> List = new List<VehicleRadioItem>
	{
		new VehicleRadioItem(2, "Da Law", "Big Baby Tape, Aarne, ICEGERGERT", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/big-baby-tape-aarne-icegergert-da-law.ogg", "02:32"),
		new VehicleRadioItem(3, "Trap Luv", "Big Baby Tape", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/big-baby-tape-trap-luv.ogg", "02:27"),
		new VehicleRadioItem(4, "Лифон (Pogodinskiy Remix)", "Uniqe, Nkeeei, Artem Shilovets, Sagara", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/uniqe-nkeeei-lifon-remix.ogg", "02:30"),
		new VehicleRadioItem(5, "ULTIMA", "SEEMEE, ICEGERGERT", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/seemee-icegergert-ultima.ogg", "02:32"),
		new VehicleRadioItem(6, "Асфальт", "Jakone, Kiliana", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/Jakone_Kiliana_Asphalt.ogg", "02:50"),
		new VehicleRadioItem(7, "Кайф ты поймала", "Konfuz", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/Konfuz_kaif.ogg", "02:27"),
		new VehicleRadioItem(8, "Эндорфин", "Макс Корж", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/Max_Korzh_endorfin.ogg", "04:29"),
		new VehicleRadioItem(9, "BRODYAGA FUNK", "Eternxlkz", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/eternxlkz-brodyaga-funk.ogg", "02:14"),
		new VehicleRadioItem(10, "Горы", "BLIZKEY", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/BLIZKEY_gori_Remix.ogg", "02:18"),
		new VehicleRadioItem(11, "Где Ты", "Три Дня Дождя", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/TRD_gde_ti.ogg", "02:23"),
		new VehicleRadioItem(12, "Отпускай", "Три Дня Дождя", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/tri_dnya_dozhdya_otpuskaj.ogg", "03:27"),
		new VehicleRadioItem(13, "Страгл", "Whole Lotta Swag", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/WholeLottaSwag_Stragl.ogg", "02:06"),
		new VehicleRadioItem(14, "WORKAL", "Whole Lotta Swag, Баста", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/Whole_Lotta_Swag_Basta_WORKAL.ogg", "02:06"),
		new VehicleRadioItem(15, "Не пара", "BUSHIDO ZHO, SODA LUV", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/BUSHIDO-ZHO_SODA-LUV-Ne_para.ogg", "01:36"),
		new VehicleRadioItem(16, "Sladki Snov Rapper 2", "FRIENDLY THUG 52 NGG", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/friendly-thug-52-ngg-sladki-snov-rapper-2-mp3.ogg", "02:14"),
		new VehicleRadioItem(17, "Legit Check", "FRIENDLY THUG 52 NGG, Big Baby Tape", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/friendly-thug-52-ngg-big-baby-tape-legit-check.ogg", "02:37"),
		new VehicleRadioItem(18, "СЧИТАЛОЧКА", "Entype, Onative, MORGENSHTERN", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/entype-onative-morgenshtern-schitalochka.ogg", "02:38"),
		new VehicleRadioItem(19, "El Problema", "MORGENSHTERN, Тимати", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/morgenshtern-timati-el-problema.ogg", "02:17"),
		new VehicleRadioItem(20, "GTA", "MORGENSHTERN", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/morgenshtern-gta.ogg", "02:07"),
		new VehicleRadioItem(21, "Новый Мерин", "MORGENSHTERN", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/morgenshtern-novyj-merin.ogg", "02:38"),
		new VehicleRadioItem(22, "РАТАТАТАТА (MORFI Remix)", "MORGENSHTERN, Витя АК, MORFI", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/morgenshtern-vitya-ak-morfi-ratatatata-morfi-remix.ogg", "02:13"),
		new VehicleRadioItem(23, "Leck", "MORGENSHTERN, Imanbek, Fetty Wap, KDDK", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/morgenshtern-imanbek-fetty-wap-kddk-leck.ogg", "02:31"),
		new VehicleRadioItem(24, "Отключаю телефон", "INSTASAMKA", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/instasamka-otklyuchayu-telefon.ogg", "02:33"),
		new VehicleRadioItem(25, "Juicy", "INSTASAMKA", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/instasamka-juicy.ogg", "02:00"),
		new VehicleRadioItem(26, "Popstar", "INSTASAMKA", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/instasamka-popstar.ogg", "02:18"),
		new VehicleRadioItem(27, "Температура", "Три дня дождя, polnalyubvi", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/tri-dnya-dozhdya-polnalyubvi-temperatura.ogg", "03:17"),
		new VehicleRadioItem(28, "ASPHALT 8", "MACAN", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/macan-asphalt-8.ogg", "02:15"),
		new VehicleRadioItem(29, "IVL", "MACAN, SCIRENA", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/macan-scirena-ivl.ogg", "03:20"),
		new VehicleRadioItem(30, "Bandana", "Big Baby Tape, Kizaru", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/big-baby-tape-kizaru-bandana.ogg", "02:31"),
		new VehicleRadioItem(31, "5 Nights Crazy", "Big Baby Tape, Kizaru", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/big-baby-tape-kizaru-5-nights-crazy.ogg", "02:19"),
		new VehicleRadioItem(32, "И Я ВЕСЬ ГОРЮ", "Kizaru", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/kizaru-i-ya-ves-goryu.ogg", "02:39"),
		new VehicleRadioItem(33, "52, HAUNTED", "ALBLAK 52, kizaru", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/alblak-52-kizaru-52-haunted.ogg", "02:33"),
		new VehicleRadioItem(34, "Full House", "Aarne, Yanix", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/aarne-yanix-full-house.ogg", "02:13"),
		new VehicleRadioItem(35, "Legacy", "Yanix, OG Buda", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/yanix-og-buda-legacy.ogg", "02:24"),
		new VehicleRadioItem(36, "DON'T PLAY, BAE", "Молодой Платон, Пошлая Молли, Yanix", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/molodoj-platon-poshlaya-molli-yanix-don-t-play-bae.ogg", "03:01"),
		new VehicleRadioItem(37, "Фиеста", "Aarne, Yanix, SEEMEE", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/aarne-yanix-seemee-fiesta.ogg", "01:51"),
		new VehicleRadioItem(38, "Выдох", "OG Buda, 163Onmyneck, Yanix", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/og-buda-163onmyneck-yanix-vydoh.ogg", "02:13"),
		new VehicleRadioItem(39, "Грусть 2", "OG Buda, Mayot", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/og-buda-mayot-grust-2.ogg", "02:24"),
		new VehicleRadioItem(40, "На волне", "MAYOT, SEEMEE", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/mayot-seemee-na-volne.ogg", "02:11"),
		new VehicleRadioItem(41, "Голодный пёс", "SEEMEE, SODA LUV", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/SEEMEE_SODA_LUV_pes.ogg", "02:51"),
		new VehicleRadioItem(42, "БИЗНЕС", "VisaGangBeatz, MAYOT, SEEMEE, 163ONMYNECK", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/VisaGangBeatz_Bussines.ogg", "03:12"),
		new VehicleRadioItem(43, "Save Dat", "Toxi$, Егор Крид", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/toxi-egor-krid-save-dat.ogg", "02:29"),
		new VehicleRadioItem(44, "ОПУСТОШЁН", "Toxi$", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/toxi-opustoshyon.ogg", "02:39"),
		new VehicleRadioItem(45, "BANDZ", "Toxi$, OG Buda", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/toxi-og-buda-bandz.ogg", "02:28"),
		new VehicleRadioItem(46, "BOROVV", "Toxi$", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/toxi-borovv.ogg", "02:10"),
		new VehicleRadioItem(47, "БЕСИТСЯ", "Toxi$, Big Baby Tape", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/toxi-big-baby-tape-besitsya.ogg", "02:26"),
		new VehicleRadioItem(48, "Милиция", "4К", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/4K-Militia.ogg", "03:03"),
		new VehicleRadioItem(49, "Навали-ка", "4К, лакоста, Kima", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/4K-Come-on.ogg", "05:23"),
		new VehicleRadioItem(50, "Задевая пальцами небеса", "9 Грамм", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/9_Gramm_-_Zadevaya_palcami_nebesa_62746124.ogg", "03:25"),
		new VehicleRadioItem(51, "2 лимузина", "Napylniik", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/1739040137_n1p6ln33k_2_l3m5z3n1.ogg", "01:56"),
		new VehicleRadioItem(52, "Обещай", "Anivar", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/Anivar_-_Obeshhajj_54477118.ogg", "02:19"),
		new VehicleRadioItem(53, "I 3 U", "AQUAKEY", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/Aquakey-I__3U.ogg", "02:10"),
		new VehicleRadioItem(54, "EVA LONELY LONELY HARDSTYLE SLOWED", "Azrxel", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/Azrxel-EvaLonelyLonelyHardstyle(Slowed).ogg", "02:18"),
		new VehicleRadioItem(55, "Slappy Tap", "Baby Melo", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/BabyMelo-SlappyTap.ogg", "01:08"),
		new VehicleRadioItem(56, "Орви", "Baby Melo", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/BabyMelo-Orvi.ogg", "02:22"),
		new VehicleRadioItem(57, "Turbo (Majestic)", "Big Baby Tape", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/big-baby-tape-turbo-majestic.ogg", "02:55"),
		new VehicleRadioItem(58, "Не плачь", "БумеR", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/bumer_-_ne_plach-2-remiks_-_bumer_-_ne_plach-2-remiks_77096806.ogg", "04:37"),
		new VehicleRadioItem(59, "Moscow Never Sleeps", "DJ SMASH", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/DjSmash-MoscowNeverSleeps.ogg", "03:54"),
		new VehicleRadioItem(60, "FAKE ID", "Rat Boy", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/FAKE-ID.ogg", "03:10"),
		new VehicleRadioItem(61, "NIGHTRIDERZ", "fleurnothappy, euro91", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/Fleurnothappy-NightriderzftEuro91.ogg", "01:46"),
		new VehicleRadioItem(62, "AIST", "FRIENDLY THUG 52 NGG", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/FriendlyThug52Ngg-Aist.ogg", "02:12"),
		new VehicleRadioItem(63, "Тает лёд (Remix)", "Грибы", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/Griby_-_Taet_Led_Shirshnev_Remix_-_taet_led_65327739.ogg", "04:06"),
		new VehicleRadioItem(64, "Hoodtrapstar", "ICEGERGERT", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/ICEGERGERT-Hoodtrapstar.ogg", "02:07"),
		new VehicleRadioItem(65, "Псих", "ICEGERGERT", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/ICEGERGERT_-_Psikh_78055593.ogg", "02:13"),
		new VehicleRadioItem(66, "Кто ты такой?!", "Лигалайз", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/Ligalajjz_-_Kto_ty_takojj_50994525.ogg", "04:36"),
		new VehicleRadioItem(67, "Блядская Натура", "Lotor", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/Lotor-is-a-Whore.ogg", "03:45"),
		new VehicleRadioItem(68, "No Wind Resistance (Opium Remix)", "Luvmykitten", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/Luvmykitten-NoWindResistance(OpiumRemix).ogg", "01:37"),
		new VehicleRadioItem(69, "Feel", "Mahmut Orhan", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/Mahmut_Orhan_-_Feel_48252032.ogg", "06:44"),
		new VehicleRadioItem(70, "Депутатский", "Mentay", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/Mentay-Depytatskiy.ogg", "01:21"),
		new VehicleRadioItem(71, "Котёнок 2", "N01R, mapt0v", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/N01R.ogg", "01:08"),
		new VehicleRadioItem(72, "Бензобак (Feat. Jeembo)", "Pharaoh", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/Pharaoh-GasTank.ogg", "02:25"),
		new VehicleRadioItem(73, "Дыши DJ Nejtrino & DJ Baur Remix", "Виктория Дайнеко", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/Record_DJ_Nejjtrino_DJ_Baur_Remiks_-_Dyshi_Remiks_71336132.ogg", "03:49"),
		new VehicleRadioItem(74, "The Rhythm of the Night", "Sean Finn, Corona", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/SeanFinn,Corona-TheRhythmoftheNight.ogg", "03:17"),
		new VehicleRadioItem(75, "untitled", "semmmyq, shinra", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/Semmmyq-UntitledftShinra.ogg", "03:07"),
		new VehicleRadioItem(76, "Пахнешь как", "SOLIDNAYA, SAKXRA", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/Solidnaya.ogg", "01:40"),
		new VehicleRadioItem(77, "Луна освещает Other Version", "TitaLayt, kugakrewceo", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/Titalayt-LunaOsvechaet.ogg", "01:39"),
		new VehicleRadioItem(78, "Boom!", "whitek3d", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/whitek3d-Boom.ogg", "01:36"),
		new VehicleRadioItem(79, "Перепутала", "SEREBRO", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/YA_pereputala_-_YA_pereputala_-_Serebro_Serebro_74919686.ogg", "03:35"),
		new VehicleRadioItem(80, "Группа Крови", "Кино", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/Kino-GruppaKrovi.ogg", "04:44"),
		new VehicleRadioItem(81, "Кукушка", "Кино", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/Cuckoo-Movie.ogg", "06:38"),
		new VehicleRadioItem(82, "Звезда По Имени Солнце", "Кино", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/Kino-Starname.ogg", "03:45"),
		new VehicleRadioItem(83, "Тампоны", "КруЭлла", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/CruElla-Tampons.ogg", "02:54"),
		new VehicleRadioItem(84, "Небо Поможет Нам", "Макс Корж", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/McskOrge-Thankyou.ogg", "03:28"),
		new VehicleRadioItem(85, "Муза", "Уннв", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/Unnv-TheMuse.ogg", "02:02"),
		new VehicleRadioItem(86, "Бошки Дымятся", "Элджей", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/Eljay-BoshSmoke.ogg", "02:30"),
		new VehicleRadioItem(87, "Бошки 2", "АлСми", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/AlSmi_Boshki_2_79387632.ogg", "02:02"),
		new VehicleRadioItem(89, "Когда тебе грустно", "Пасош", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/pasosh-kogda-tebe-grustno.ogg", "02:41"),
		new VehicleRadioItem(90, "Радость", "Бонд с кнопкой", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/bond-s-knopkoy-radost.ogg", "03:13"),
		new VehicleRadioItem(91, "Плак-Плак", "IC3PEAK", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/ic-peak-plak-plak.ogg", "03:24"),
		new VehicleRadioItem(92, "Нимфоманка", "Монеточка", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/monetochka-nimfomanka.ogg", "02:41"),
		new VehicleRadioItem(93, "Весело и грустно", "IC3PEAK feat. Хаски", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/ic-peak-feat-khaski-veselo-i-grustno.ogg", "03:15"),
		new VehicleRadioItem(94, "Я люблю тебя", "KSB muzic", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/ksb-muzic-ya-lyublyu-tebya.ogg", "02:27"),
		new VehicleRadioItem(95, "Ты", "KSB muzic", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/ksb-muzic-ty.ogg", "02:29"),
		new VehicleRadioItem(96, "Смерти больше нет", "IC3PEAK", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/ic-peak-smerti-bolshe-net.ogg", "03:60"),
		new VehicleRadioItem(97, "Обнимай", "Бонд с кнопкой", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/bond-s-knopkoy-obnimay.ogg", "02:55"),
		new VehicleRadioItem(98, "Middle Fingers Up", "Attila", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/attila-middle-fingers-up.ogg", "02:38"),
		new VehicleRadioItem(99, "я очень устал", "Пасош", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/pasosh-ya-ochen-ustal.ogg", "03:26"),
		new VehicleRadioItem(100, "Кухни", "Бонд с кнопкой", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/bond-s-knopkoy-kukhni.ogg", "02:13"),
		new VehicleRadioItem(101, "Декаданс", "Бонд с кнопкой", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/bond-s-knopkoy-dekadans.ogg", "03:03"),
		new VehicleRadioItem(102, "Белая ночь", "ray!", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/ray-belaya-noch.ogg", "02:21"),
		new VehicleRadioItem(103, "Марш", "IC3PEAK", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/ic-peak-marsh.ogg", "02:33"),
		new VehicleRadioItem(104, "Wake Me up When September Ends", "Green Day", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/green-day-wake-me-up-when-september-ends.ogg", "04:46"),
		new VehicleRadioItem(106, "Водка 3", "Джон Гарик", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/dzhon-garik-vodka-.ogg", "02:59"),
		new VehicleRadioItem(105, "Paranoid", "Black Sabbath", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/black-sabbath-paranoid.ogg", "02:53"),
		new VehicleRadioItem(107, "Россия", "Пасош", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/pasosh-rossiya.ogg", "04:16"),
		new VehicleRadioItem(108, "Падать в грязь", "монеточка", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/monetochka-padat-v-gryaz.ogg", "02:49"),
		new VehicleRadioItem(109, "ДЕП", "KSB muzic", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/ksb-muzic-dep.ogg", "03:11"),
		new VehicleRadioItem(110, "BRITNEY", "OBLADAET", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/obladaet-britney.ogg", "02:54"),
		new VehicleRadioItem(111, "Каждый раз", "Монеточка", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/monetochka-kazhdyy-raz.ogg", "03:30"),
		new VehicleRadioItem(112, "ZIDANE", "OBLADAET", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/obladaet-zidane.ogg", "03:33"),
		new VehicleRadioItem(113, "Maison Margiela", "xxxmanera", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/xxxmanera-maison-margiela.ogg", "03:02"),
		new VehicleRadioItem(114, "Папина любовница", "Монеточка", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/monetochka-papina-lyubovnitsa.ogg", "03:30"),
		new VehicleRadioItem(115, "War Pigs", "Black Sabbath", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/black-sabbath-war-pigs.ogg", "07:55"),
		new VehicleRadioItem(117, "Уважаю мужчин", "Enina", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/enina-uvazhayu-muzhchin.ogg", "02:03"),
		new VehicleRadioItem(118, "Заново завоевать", "Pepel Nahudi", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/pepel-nahudi-zanovo-zavoevat.ogg", "01:53"),
		new VehicleRadioItem(119, "КАЖДЫЙ ДЕНЬ", "Pepel Nahudi", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/pepel-nahudi-kazhdyy-den.ogg", "01:53"),
		new VehicleRadioItem(120, "I Hate Love", "Baby Cute", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/baby-cute-i-hate-love.ogg", "02:27"),
		new VehicleRadioItem(121, "sippin’", "Baby Cute", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/baby-cute-sippin-.ogg", "01:58"),
		new VehicleRadioItem(122, "6AM в Будапеште", "OG Buda", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/og-buda-am-v-budapeshte.ogg", "03:07"),
		new VehicleRadioItem(123, "Алкоголь", "Yanix", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/yanix-alkogol.ogg", "02:26"),
		new VehicleRadioItem(124, "УберСекс", "Enina", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/enina-uberseks.ogg", "01:52"),
		new VehicleRadioItem(125, "архангелы", "Pepel Nahudi", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/pepel-nahudi-arkhangely.ogg", "01:52"),
		new VehicleRadioItem(126, "Прыгаю", "Enina", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/enina-prygayu.ogg", "02:17"),
		new VehicleRadioItem(128, "Хочу К Тебе", "Yanix, Thomas Mraz", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/yanix-thomas-mraz-khochu-k-tebe.ogg", "04:01"),
		new VehicleRadioItem(127, "кончил", "Enina", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/enina-konchil.ogg", "02:11"),
		new VehicleRadioItem(130, "Forks & Knives", "OBLADAET", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/obladaet-forks-knives.ogg", "02:27"),
		new VehicleRadioItem(129, "Ненадолго", "Pepel Nahudi", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/pepel-nahudi-nenadolgo.ogg", "02:28"),
		new VehicleRadioItem(131, "Выключатель", "163ONMYNECK", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/-onmyneck-vyklyuchatel.ogg", "01:35"),
		new VehicleRadioItem(134, "Дай мне", "Pepel Nahudi", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/pepel-nahudi-day-mne.ogg", "01:55"),
		new VehicleRadioItem(132, "EX", "Enina", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/enina-ex.ogg", "02:03"),
		new VehicleRadioItem(136, "Биг бой слайм", "OG Buda", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/og-buda-big-boy-slaym.ogg", "02:09"),
		new VehicleRadioItem(133, "Вкопанные", "молодой калуга, 163ONMYNECK", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/molodoy-kaluga-onmyneck-vkopannye.ogg", "01:53"),
		new VehicleRadioItem(135, "Баобаб", "ivanzolo2004", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/ivanzolo-baobab.ogg", "02:15"),
		new VehicleRadioItem(137, "Кто-то ещё", "Yanix", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/yanix-kto-to-eshchyo.ogg", "03:13"),
		new VehicleRadioItem(139, "Фиеста", "Aarne, Yanix, SEEMEE", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/aarne-yanix-seemee-fiesta.ogg", "01:53"),
		new VehicleRadioItem(138, "Наследство", "ICEGERGERT, SKY RAE", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/icegergert-sky-rae-nasledstvo.ogg", "02:11"),
		new VehicleRadioItem(140, "Mamacita", "Yanix", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/yanix-mamacita.ogg", "02:33"),
		new VehicleRadioItem(141, "Unknown Name", "GORILLA GLUE, LIL NAKUR — Браги два бидона (www.lightaudio.ru).", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/gorilla-glue-lil-nakur-bragi-dva-bidona-www-lightaudio-ru-unknown-name.ogg", "02:29"),
		new VehicleRadioItem(142, "tab on me", "Baby Cute", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/baby-cute-tab-on-me.ogg", "02:17"),
		new VehicleRadioItem(143, "Крит", "OG Buda feat. Toxi$", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/og-buda-feat-toxi-krit.ogg", "02:38"),
		new VehicleRadioItem(144, "money flow", "Baby Cute", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/baby-cute-money-flow.ogg", "02:18"),
		new VehicleRadioItem(145, "Отцы и дети", "Гуф, ICEGERGERT", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/guf-icegergert-ottsy-i-deti.ogg", "03:17"),
		new VehicleRadioItem(147, "ЖМУРКИ", "163ONMYNECK", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/-onmyneck-zhmurki.ogg", "02:08"),
		new VehicleRadioItem(148, "Йупи Йо", "Scally Milano feat. 163ONMYNECK, MAYOT", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/scally-milano-feat-onmyneck-mayot-yupi-yo.ogg", "02:20"),
		new VehicleRadioItem(149, "Revenge", "XXXTENTACION", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/xxxtentacion-revenge.ogg", "02:01"),
		new VehicleRadioItem(151, "Benzo Gang Money", "Big Baby Tape", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/big-baby-tape-benzo-gang-money.ogg", "02:40"),
		new VehicleRadioItem(152, "Ex Bitch", "XXXTENTACION", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/xxxtentacion-ex-bitch.ogg", "02:02"),
		new VehicleRadioItem(154, "ТЫ ТУПАЯ ИЛИ ГЛУПЫЙ", "blago white", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/blago-white-ty-tupaya-ili-glupyy.ogg", "01:57"),
		new VehicleRadioItem(155, "СВАГА", "HELLOVERCAVI, SODA LUV", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/hellovercavi-soda-luv-svaga.ogg", "01:39"),
		new VehicleRadioItem(156, "vodila", "BUSHIDO ZHO", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/bushido-zho-vodila.ogg", "01:51"),
		new VehicleRadioItem(157, "HALLOWEEN", "BUSHIDO ZHO", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/bushido-zho-halloween.ogg", "02:01"),
		new VehicleRadioItem(158, "до сих пор", "MAYOT", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/mayot-do-sikh-por.ogg", "03:12"),
		new VehicleRadioItem(159, "ненавижу", "MAYOT", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/mayot-nenavizhu.ogg", "01:57"),
		new VehicleRadioItem(161, "Hope", "XXXTENTACION", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/xxxtentacion-hope.ogg", "01:51"),
		new VehicleRadioItem(162, "Лето", "MAYOT", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/mayot-leto.ogg", "02:04"),
		new VehicleRadioItem(163, "Look At Me!", "XXXTENTACION", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/xxxtentacion-look-at-me-.ogg", "02:07"),
		new VehicleRadioItem(164, "Gucci Gang", "Lil Pump", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/lil-pump-gucci-gang.ogg", "02:05"),
		new VehicleRadioItem(165, "Gimme the Loot", "The Notorious B.I.G.", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/the-notorious-b-i-g-gimme-the-loot.ogg", "04:47"),
		new VehicleRadioItem(166, "ACAB", "Big Baby Tape", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/big-baby-tape-acab.ogg", "02:11"),
		new VehicleRadioItem(167, "Кукареку", "Lil Pump, Margo", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/lil-pump-margo-kukareku.ogg", "03:22"),
		new VehicleRadioItem(168, "Gimme the Loot", "Big Baby Tape", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/big-baby-tape-gimme-the-loot.ogg", "02:16"),
		new VehicleRadioItem(169, "Wasabi", "Big Baby Tape", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/big-baby-tape-wasabi.ogg", "01:30"),
		new VehicleRadioItem(170, "Surname (Prod. DJ Tape & Aarne)", "Big Baby Tape", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/big-baby-tape-surname-prod-dj-tape-aarne-.ogg", "02:38"),
		new VehicleRadioItem(172, "Бигасс", "SODA LUV, WHY BERRY", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/soda-luv-why-berry-bigass.ogg", "02:23"),
		new VehicleRadioItem(171, "Cristal & МОЁТ", "MORGENSHTERN, SODA LUV, blago white, OG Buda, MAYOT", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/morgenshtern-soda-luv-blago-white-og-buda-mayot-cristal-moyot.ogg", "03:40"),
		new VehicleRadioItem(173, "SAD!", "XXXTENTACION", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/xxxtentacion-sad-.ogg", "02:47"),
		new VehicleRadioItem(174, "Flip Phone", "Big Baby Tape", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/big-baby-tape-flip-phone.ogg", "02:20"),
		new VehicleRadioItem(175, "ЯЛРС", "SODA LUV", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/soda-luv-yalrs.ogg", "02:11"),
		new VehicleRadioItem(176, "Moonlight", "XXXTENTACION", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/xxxtentacion-moonlight.ogg", "02:16"),
		new VehicleRadioItem(178, "Мяу", "Heronwater", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/heronwater-myau.ogg", "02:11"),
		new VehicleRadioItem(177, "Говорят чо", "LOVV66, Blago White", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/lovv-blago-white-govoryat-cho.ogg", "02:46"),
		new VehicleRadioItem(179, "Hokage", "Big Baby Tape", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/big-baby-tape-hokage.ogg", "02:55"),
		new VehicleRadioItem(180, "1000 Shells", "Big Baby Tape x Loco OG Rocka", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/big-baby-tape-x-loco-og-rocka-shells.ogg", "03:11"),
		new VehicleRadioItem(181, "07. Vampire Type Bitch", "Big Baby Tape", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/big-baby-tape-vampire-type-bitch.ogg", "03:11"),
		new VehicleRadioItem(182, "Море", "MAYOT feat. FEDUK", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/mayot-feat-feduk-more.ogg", "03:21"),
		new VehicleRadioItem(183, "Lithium", "Nirvana", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/nirvana-lithium.ogg", "04:18"),
		new VehicleRadioItem(184, "Drain You", "Nirvana", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/nirvana-drain-you.ogg", "03:44"),
		new VehicleRadioItem(185, "Ice Baby", "MARGO", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/margo-ice-baby.ogg", "02:16"),
		new VehicleRadioItem(186, "Tha Malchik", "blago white", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/blago-white-tha-malchik.ogg", "03:01"),
		new VehicleRadioItem(187, "Autopoetry", "Boulevard Depo, SP4K", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/boulevard-depo-sp-k-autopoetry.ogg", "02:26"),
		new VehicleRadioItem(188, "Balaclava (Prod. DJ Tape & Serge Laconic)", "Big Baby Tape", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/big-baby-tape-balaclava-prod-dj-tape-serge-laconic-.ogg", "03:39"),
		new VehicleRadioItem(190, "Angry toy$", "Boulevard Depo", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/boulevard-depo-angry-toy-.ogg", "02:07"),
		new VehicleRadioItem(189, "AYОЙ", "Boulevard Depo", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/boulevard-depo-ayoy.ogg", "02:21"),
		new VehicleRadioItem(191, "b*tches And Money Go", "Baby Cute", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/baby-cute-b-tches-and-money-go.ogg", "02:22"),
		new VehicleRadioItem(192, "BURNOUT", "BOULEVARD DEPO", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/boulevard-depo-burnout.ogg", "02:25"),
		new VehicleRadioItem(193, "ТАХО", "Heronwater", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/heronwater-takho.ogg", "01:46"),
		new VehicleRadioItem(194, "About A Girl", "Nirvana", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/nirvana-about-a-girl.ogg", "02:47"),
		new VehicleRadioItem(195, "Dumb", "Nirvana", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/nirvana-dumb.ogg", "02:30"),
		new VehicleRadioItem(196, "70 BARS", "Heronwater", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/heronwater-bars.ogg", "03:27"),
		new VehicleRadioItem(198, "как же он силён", "СЕРЕГА ПИРАТ, Barikader", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/serega-pirat-barikader-kak-zhe-on-silyon.ogg", "02:55"),
		new VehicleRadioItem(199, "КТО СКАЗАЛ МЯУ?", "GSPD", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/gspd-kto-skazal-myau-.ogg", "03:28"),
		new VehicleRadioItem(200, "Девочка с картинки", "Егор Крид", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/egor-krid-devochka-s-kartinki.ogg", "02:28"),
		new VehicleRadioItem(201, "NFS Underground", "GSPD", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/gspd-nfs-underground.ogg", "03:15"),
		new VehicleRadioItem(202, "Not for Me", "GLORY O'VISION, GUZAR", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/glory-o-vision-guzar-not-for-me.ogg", "02:31"),
		new VehicleRadioItem(203, "Младшая сестра (prod. Je Sai x Вневесомости x XWinner) (prod. Je…", "дора", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/dora-mladshaya-sestra-prod-je-sai-x-vnevesomosti-x-xwinner-prod-je-.ogg", "03:43"),
		new VehicleRadioItem(204, "slave to the rhythm", "Kai Angel", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/kai-angel-slave-to-the-rhythm.ogg", "01:37"),
		new VehicleRadioItem(205, "Тп на аме", "Серега Пират", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/serega-pirat-tp-na-ame.ogg", "02:36"),
		new VehicleRadioItem(207, "СТИКЕР", "CMH, Lida", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/cmh-lida-stiker.ogg", "02:13"),
		new VehicleRadioItem(208, "ЭЛЕКТРОКЛУБ", "GSPD", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/gspd-elektroklub.ogg", "02:49"),
		new VehicleRadioItem(209, "ЧСВ", "Lida, Серега Пират", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/lida-serega-pirat-chsv.ogg", "03:21"),
		new VehicleRadioItem(211, "Евродэнс", "GSPD", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/gspd-evrodens.ogg", "03:40"),
		new VehicleRadioItem(212, "Ночь", "DK", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/dk-noch.ogg", "02:11"),
		new VehicleRadioItem(213, "ТРЯСИ", "Toxi$, Lida", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/toxi-lida-tryasi.ogg", "02:59"),
		new VehicleRadioItem(214, "РПТ", "CMH", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/cmh-rpt.ogg", "02:45"),
		new VehicleRadioItem(215, "бэйслайн бизнес", "CMH, mzlff", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/cmh-mzlff-beyslayn-biznes.ogg", "01:53"),
		new VehicleRadioItem(216, "Мемы", "DK x CMH", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/dk-x-cmh-memy.ogg", "03:52"),
		new VehicleRadioItem(217, "Эмо хардкор", "Lida feat. ФРИК ПАТИ", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/lida-feat-frik-pati-emo-khardkor.ogg", "02:20"),
		new VehicleRadioItem(218, "Секс", "Lida", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/lida-seks.ogg", "02:12"),
		new VehicleRadioItem(219, "Где твой идол", "DK", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/dk-gde-tvoy-idol.ogg", "02:49"),
		new VehicleRadioItem(220, "ДИСКО ДЕВОЧКА", "CMH", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/cmh-disko-devochka.ogg", "03:12"),
		new VehicleRadioItem(221, "Дорадура", "дора", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/dora-doradura.ogg", "02:15"),
		new VehicleRadioItem(222, "PRAXX", "DK", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/dk-praxx.ogg", "03:46"),
		new VehicleRadioItem(223, "Всё в порядке", "DK", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/dk-vsyo-v-poryadke.ogg", "02:36"),
		new VehicleRadioItem(224, "Таро", "ЕГОР КРИД feat. Тenderlybae, Егорик", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/egor-krid-feat-tenderlybae-egorik-taro.ogg", "03:21"),
		new VehicleRadioItem(225, "паранойя", "CMH, МУККА", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/cmh-mukka-paranoyya.ogg", "03:23"),
		new VehicleRadioItem(226, "Силиконовый Гном", "Мэйби Бэйби", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/meybi-beybi-silikonovyy-gnom.ogg", "03:33"),
		new VehicleRadioItem(227, "Аскорбинка", "МЭЙБИ БЭЙБИ", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/meybi-beybi-askorbinka.ogg", "02:10"),
		new VehicleRadioItem(228, "Виновата сама..", "Платина", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/platina-vinovata-sama-.ogg", "02:43"),
		new VehicleRadioItem(229, "SKIN$", "CMH", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/cmh-skin-.ogg", "01:45"),
		new VehicleRadioItem(230, "hate core", "mzlff, Слава КПСС, CMH", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/mzlff-slava-kpss-cmh-hate-core.ogg", "02:47"),
		new VehicleRadioItem(231, "All My Members Are CEO", "FRIENDLY THUG 52 NGG", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/friendly-thug-ngg-all-my-members-are-ceo.ogg", "01:39"),
		new VehicleRadioItem(232, "Барбисайз", "дора, МЭЙБИ БЭЙБИ", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/dora-meybi-beybi-barbisayz.ogg", "03:05"),
		new VehicleRadioItem(233, "AMMO", "FRIENDLY THUG 52 NGG", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/friendly-thug-ngg-ammo.ogg", "01:54"),
		new VehicleRadioItem(234, "Мальчик на девятке", "DEAD BLONDE", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/dead-blonde-malchik-na-devyatke.ogg", "03:36"),
		new VehicleRadioItem(235, "Бесприданница", "DeadBlonde & Nevsky", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/deadblonde-nevsky-bespridannitsa.ogg", "03:01"),
		new VehicleRadioItem(236, "GDE PAPA?", "BOOKER", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/booker-gde-papa-.ogg", "02:36"),
		new VehicleRadioItem(237, "У России три пути", "GSPD, DEAD BLONDE", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/gspd-dead-blonde-u-rossii-tri-puti.ogg", "02:46"),
		new VehicleRadioItem(238, "ЛАДА ТУРБО СПЕЙС", "Lida", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/lida-lada-turbo-speys.ogg", "02:05"),
		new VehicleRadioItem(239, "Фото со звездой", "Lida", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/lida-foto-so-zvezdoy.ogg", "02:03"),
		new VehicleRadioItem(240, "Завидуют", "Платина", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/platina-zaviduyut.ogg", "02:17"),
		new VehicleRadioItem(241, "Евробит", "Lida, GSPD", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/lida-gspd-evrobit.ogg", "02:46"),
		new VehicleRadioItem(242, "Платина", "Jakone, A.V.G", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/jakone-a-v-g-platina.ogg", "01:44"),
		new VehicleRadioItem(243, "Пина Колада", "CMH", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/cmh-pina-kolada.ogg", "02:32"),
		new VehicleRadioItem(244, "Тамагочи", "МЭЙБИ БЭЙБИ, алёна швец.", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/meybi-beybi-alyona-shvets-tamagochi.ogg", "02:53"),
		new VehicleRadioItem(245, "parasocial freestyle", "Kai Angel", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/kai-angel-parasocial-freestyle.ogg", "01:51"),
		new VehicleRadioItem(246, "prick", "glaive", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/glaive-prick.ogg", "02:15"),
		new VehicleRadioItem(247, "Переплетено", "Oxxxymiron", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/oxxxymiron-perepleteno.ogg", "04:52"),
		new VehicleRadioItem(248, "Can You Feel My Heart", "Bring Me The Horizon", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/bring-me-the-horizon-can-you-feel-my-heart.ogg", "03:48"),
		new VehicleRadioItem(249, "Шиза", "БРЕДИШЬ", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/bredish-shiza.ogg", "01:53"),
		new VehicleRadioItem(250, "Shadow Moses", "Bring Me The Horizon", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/bring-me-the-horizon-shadow-moses.ogg", "04:04"),
		new VehicleRadioItem(251, "Theme Music", "DOOM", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/doom-theme-music.ogg", "07:53"),
		new VehicleRadioItem(252, "BABY", "Molodoy Vladimir", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/molodoy-vladimir-baby.ogg", "01:14"),
		new VehicleRadioItem(253, "Ринопластика (Surgery)", "9mice, Kai Angel", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/-mice-kai-angel-rinoplastika-surgery-.ogg", "01:56"),
		new VehicleRadioItem(254, "Glass Room", "Sam C.S.", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/sam-c-s-glass-room.ogg", "02:18"),
		new VehicleRadioItem(255, "21 Guns", "Green Day", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/green-day-guns.ogg", "05:23"),
		new VehicleRadioItem(256, "Holiday", "Green Day", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/green-day-holiday.ogg", "03:54"),
		new VehicleRadioItem(257, "Толпы", "madk1d", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/madk-d-tolpy.ogg", "01:31"),
		new VehicleRadioItem(258, "Танцуй !", "Сплин", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/splin-tantsuy-.ogg", "04:11"),
		new VehicleRadioItem(259, "рехаб", "madk1d", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/madk-d-rekhab.ogg", "01:32"),
		new VehicleRadioItem(260, "bastard", "glaive", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/glaive-bastard.ogg", "02:04"),
		new VehicleRadioItem(261, "Моё сердце", "Сплин", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/splin-moyo-serdtse.ogg", "04:10"),
		new VehicleRadioItem(262, "IMYA", "9mice", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/-mice-imya.ogg", "02:02"),
		new VehicleRadioItem(263, "X1v1v1d3", "nxvctresx", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/nxvctresx-x-v-v-d-.ogg", "02:10"),
		new VehicleRadioItem(264, "Ханнамонтана", "Пошлая Молли", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/poshlaya-molli-khannamontana.ogg", "03:11"),
		new VehicleRadioItem(265, "LIPSTICK", "Kai Angel, 9mice", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/kai-angel-mice-lipstick.ogg", "01:59"),
		new VehicleRadioItem(266, "дырки в штанах", "madk1d", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/madk-d-dyrki-v-shtanakh.ogg", "01:47"),
		new VehicleRadioItem(267, "Дочь самурая", "Сплин", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/splin-doch-samuraya.ogg", "03:37"),
		new VehicleRadioItem(268, "astrid", "glaive", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/glaive-astrid.ogg", "01:43"),
		new VehicleRadioItem(269, "Before I Forget", "Slipknot", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/slipknot-before-i-forget.ogg", "04:39"),
		new VehicleRadioItem(270, "Sleepwalking", "Bring Me The Horizon", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/bring-me-the-horizon-sleepwalking.ogg", "03:51"),
		new VehicleRadioItem(271, "Unsainted", "Slipknot", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/slipknot-unsainted.ogg", "04:21"),
		new VehicleRadioItem(272, "Лига Опасного Интернета", "Oxxxymiron", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/oxxxymiron-liga-opasnogo-interneta.ogg", "02:21"),
		new VehicleRadioItem(273, "Duality", "Slipknot", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/slipknot-duality.ogg", "04:13"),
		new VehicleRadioItem(274, "Там, где нас нет", "Oxxxymiron", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/oxxxymiron-tam-gde-nas-net.ogg", "04:26"),
		new VehicleRadioItem(275, "stranger", "9mice", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/-mice-stranger.ogg", "02:18"),
		new VehicleRadioItem(276, "МИР ГОРИТ", "Oxxxymiron", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/oxxxymiron-mir-gorit.ogg", "03:26"),
		new VehicleRadioItem(278, "Wait And Bleed", "Slipknot", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/slipknot-wait-and-bleed.ogg", "02:28"),
		new VehicleRadioItem(277, "god is dead", "glaive", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/glaive-god-is-dead.ogg", "02:12"),
		new VehicleRadioItem(279, "Орбит  без сахара", "Сплин", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/splin-orbit-bez-sakhara.ogg", "02:18"),
		new VehicleRadioItem(280, "Eyeless", "Slipknot", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/slipknot-eyeless.ogg", "03:57"),
		new VehicleRadioItem(281, "Сучка", "ЛСП", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/lsp-suchka.ogg", "03:15"),
		new VehicleRadioItem(282, "Throne", "Bring Me The Horizon", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/bring-me-the-horizon-throne.ogg", "03:12"),
		new VehicleRadioItem(283, "Тело", "ЛСП", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/lsp-telo.ogg", "03:45"),
		new VehicleRadioItem(284, "1984", "glaive", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/glaive-.ogg", "02:31"),
		new VehicleRadioItem(285, "Psychosocial", "Slipknot", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/slipknot-psychosocial.ogg", "04:44"),
		new VehicleRadioItem(286, "Дежавю", "kizaru", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/kizaru-dezhavyu.ogg", "02:54"),
		new VehicleRadioItem(287, "Город под подошвой", "Oxxxymiron", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/oxxxymiron-gorod-pod-podoshvoy.ogg", "03:50"),
		new VehicleRadioItem(288, "Fake ID", "kizaru, ICEGERGERT", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/kizaru-icegergert-fake-id.ogg", "03:50"),
		new VehicleRadioItem(289, "Мишка (feat. KATERINA)", "Пошлая Молли feat. KATERINA", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/poshlaya-molli-feat-katerina-mishka-feat-katerina-.ogg", "02:39"),
		new VehicleRadioItem(290, "Все хотят меня поцеловать", "Пошлая Молли", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/poshlaya-molli-vse-khotyat-menya-potselovat.ogg", "02:25"),
		new VehicleRadioItem(291, "Контракт", "Пошлая Молли", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/poshlaya-molli-kontrakt.ogg", "03:25"),
		new VehicleRadioItem(292, "Типичная вечеринка с бассейном", "Пошлая Молли", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/poshlaya-molli-tipichnaya-vecherinka-s-basseynom.ogg", "04:34"),
		new VehicleRadioItem(293, "Райские цветы", "Пошлая Молли", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/poshlaya-molli-rayskie-tsvety.ogg", "02:19"),
		new VehicleRadioItem(294, "Ползать", "ЛСП", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/lsp-polzat.ogg", "02:40"),
		new VehicleRadioItem(295, "Всего лишь друг", "DEAD BLONDE", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/dead-blonde-vsego-lish-drug.ogg", "03:29"),
		new VehicleRadioItem(296, "Банкомат", "DEAD BLONDE", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/dead-blonde-bankomat.ogg", "03:20"),
		new VehicleRadioItem(299, "NOMINALO", "MORGENSHTERN", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/morgenshtern-nominalo.ogg", "02:12"),
		new VehicleRadioItem(300, "SHOW", "MORGENSHTERN", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/morgenshtern-show.ogg", "01:39"),
		new VehicleRadioItem(301, "Новый Мерен", "MORGENSHTERN", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/morgenshtern-novyy-meren.ogg", "02:33"),
		new VehicleRadioItem(302, "ARISTOCRAT", "MORGENSHTERN", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/morgenshtern-aristocrat.ogg", "02:07"),
		new VehicleRadioItem(303, "ПОВОД", "MORGENSHTERN", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/morgenshtern-povod.ogg", "02:34"),
		new VehicleRadioItem(304, "FFGM", "Big Baby Tape", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/big-baby-tape-ffgm.ogg", "01:39"),
		new VehicleRadioItem(305, "ДУЛО", "MORGENSHTERN", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/morgenshtern-dulo.ogg", "02:07"),
		new VehicleRadioItem(306, "witchblades", "Lil Peep, Lil Tracy", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/lil-peep-lil-tracy-witchblades.ogg", "02:30"),
		new VehicleRadioItem(307, "Pretty Passenger", "xxxmanera", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/xxxmanera-pretty-passenger.ogg", "02:06"),
		new VehicleRadioItem(308, "Дую, нюхаю и пью", "YUNG TRAPPA", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/yung-trappa-duyu-nyukhayu-i-pyu.ogg", "03:03"),
		new VehicleRadioItem(309, "abcdefu", "GAYLE", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/gayle-abcdefu.ogg", "02:49"),
		new VehicleRadioItem(310, "Я Хороший", "Yung Trappa", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/yung-trappa-ya-khoroshiy.ogg", "04:11"),
		new VehicleRadioItem(311, "el Diablo", "Machine Gun Kelly", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/machine-gun-kelly-el-diablo.ogg", "02:27"),
		new VehicleRadioItem(312, "ПОСОСИ", "MORGENSHTERN", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/morgenshtern-pososi.ogg", "02:11"),
		new VehicleRadioItem(314, "На квартале", "YUNG TRAPPA", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/yung-trappa-na-kvartale.ogg", "03:19"),
		new VehicleRadioItem(313, "I Think I'm OKAY", "Machine Gun Kelly, YUNGBLUD, Travis Barker", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/machine-gun-kelly-yungblud-travis-barker-i-think-i-m-okay.ogg", "02:51"),
		new VehicleRadioItem(315, "PABLO", "MORGENSHTERN", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/morgenshtern-pablo.ogg", "01:54"),
		new VehicleRadioItem(316, "ПАЦАНЫ II", "GONE.Fludd", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/gone-fludd-patsany-ii.ogg", "03:38"),
		new VehicleRadioItem(317, "Trapazoid", "kizaru", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/kizaru-trapazoid.ogg", "02:54"),
		new VehicleRadioItem(318, "Cadillac", "MORGENSHTERN, Элджей", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/morgenshtern-eldzhey-cadillac.ogg", "02:58"),
		new VehicleRadioItem(319, "Давай кинем барыгу", "SIL-A, Yung Trappa", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/sil-a-yung-trappa-davay-kinem-barygu.ogg", "03:41"),
		new VehicleRadioItem(320, "Молодые боссы", "YUNG TRAPPA feat. Sil-A", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/yung-trappa-feat-sil-a-molodye-bossy.ogg", "03:29"),
		new VehicleRadioItem(321, "El Problema", "MORGENSHTERN, Тимати", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/morgenshtern-timati-el-problema.ogg", "02:18"),
		new VehicleRadioItem(322, "Never Broke Again", "xxxmanera", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/xxxmanera-never-broke-again.ogg", "01:49"),
		new VehicleRadioItem(323, "Awful Things", "Lil Peep", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/lil-peep-awful-things.ogg", "03:35"),
		new VehicleRadioItem(324, "The Next Episode", "Dr. Dre feat. Snoop Dogg", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/dr-dre-feat-snoop-dogg-the-next-episode.ogg", "02:42"),
		new VehicleRadioItem(325, "Down with the Sickness", "Disturbed", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/disturbed-down-with-the-sickness.ogg", "04:40"),
		new VehicleRadioItem(326, "Candy", "Machine Gun Kelly feat. Trippie Redd", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/machine-gun-kelly-feat-trippie-redd-candy.ogg", "02:37"),
		new VehicleRadioItem(327, "forget me too", "Machine Gun Kelly, Halsey", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/machine-gun-kelly-halsey-forget-me-too.ogg", "02:52"),
		new VehicleRadioItem(328, "Still D.R.E.", "Dr. Dre feat. Snoop Dogg", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/dr-dre-feat-snoop-dogg-still-d-r-e-.ogg", "04:31"),
		new VehicleRadioItem(329, "Right Here", "Lil Peep", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/lil-peep-right-here.ogg", "02:58"),
		new VehicleRadioItem(330, "Save That Shit", "Lil Peep", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/lil-peep-save-that-shit.ogg", "03:52"),
		new VehicleRadioItem(331, "Spotlight", "Marshmello, Lil Peep", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/marshmello-lil-peep-spotlight.ogg", "02:58"),
		new VehicleRadioItem(332, "Накуримся, напьемся", "Кишлак", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/kishlak-nakurimsya-napemsya.ogg", "02:26"),
		new VehicleRadioItem(333, "Скажи мне кто ты", "xxxmanera", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/xxxmanera-skazhi-mne-kto-ty.ogg", "02:13"),
		new VehicleRadioItem(334, "Зашей", "GONE.Fludd x IROH", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/gone-fludd-x-iroh-zashey.ogg", "03:16"),
		new VehicleRadioItem(335, "КУБИК ЛЬДА", "GONE.Fludd", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/gone-fludd-kubik-lda.ogg", "02:21"),
		new VehicleRadioItem(336, "⨢M\u031fA\u031fY\u031fH\u031fE\u031fM\u031f⨢", "тёмный принц", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/tyomnyy-prints-m-a-y-h-e-m-.ogg", "01:50"),
		new VehicleRadioItem(337, "Апноэ", "Кишлак", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/kishlak-apnoe.ogg", "02:30"),
		new VehicleRadioItem(338, "Самый лучший день", "Кишлак", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/kishlak-samyy-luchshiy-den.ogg", "01:34"),
		new VehicleRadioItem(339, "Плохая Сука", "GONE.Fludd", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/gone-fludd-plokhaya-suka.ogg", "02:09"),
		new VehicleRadioItem(340, "Я диско шар", "Кишлак", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/kishlak-ya-disko-shar.ogg", "02:07"),
		new VehicleRadioItem(341, "отвратительный король", "тёмный принц", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/tyomnyy-prints-otvratitelnyy-korol.ogg", "01:52"),
		new VehicleRadioItem(342, "Дрочу на твои фото", "Кишлак", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/kishlak-drochu-na-tvoi-foto.ogg", "02:43"),
		new VehicleRadioItem(343, "Проснулся В Темноте", "GONE.Fludd", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/gone-fludd-prosnulsya-v-temnote.ogg", "02:45"),
		new VehicleRadioItem(344, "Decadence", "Disturbed", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/disturbed-decadence.ogg", "03:25"),
		new VehicleRadioItem(345, "Я уёбываю в джаз", "Кишлак", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/kishlak-ya-uyobyvayu-v-dzhaz.ogg", "02:26"),
		new VehicleRadioItem(346, "в клубе", "темный принц", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/temnyy-prints-v-klube.ogg", "01:52"),
		new VehicleRadioItem(347, "ПАПА", "тёмный принц, tewiq, FORTUNA 812", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/tyomnyy-prints-tewiq-fortuna-papa.ogg", "01:44"),
		new VehicleRadioItem(348, "Money long", "kizaru", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/kizaru-money-long.ogg", "02:16"),
		new VehicleRadioItem(349, "Ржавый", "Кишлак", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/kishlak-rzhavyy.ogg", "02:21"),
		new VehicleRadioItem(350, "Моя Тень и Я", "kizaru", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/kizaru-moya-ten-i-ya.ogg", "02:50"),
		new VehicleRadioItem(351, "Big Tymers", "Big Baby Tape, kizaru", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/big-baby-tape-kizaru-big-tymers.ogg", "03:12"),
		new VehicleRadioItem(352, "Haunted House", "Aarne, Big Baby Tape, kizaru", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/aarne-big-baby-tape-kizaru-haunted-house.ogg", "02:34"),
		new VehicleRadioItem(353, "КРАСНЫЙ ФЛАГ", "MORGENSHTERN", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/morgenshtern-krasnyy-flag.ogg", "02:27"),
		new VehicleRadioItem(355, "shadowfiend", "Shadowraze", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/shadowraze-shadowfiend.ogg", "02:24"),
		new VehicleRadioItem(354, "День X", "MORGENSHTERN", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/morgenshtern-den-x.ogg", "02:29"),
		new VehicleRadioItem(356, "Последний танец", "TINI LIN, babylaurenne", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/tini-lin-babylaurenne-posledniy-tanets.ogg", "02:11"),
		new VehicleRadioItem(357, "showdown", "Shadowraze", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/shadowraze-showdown.ogg", "02:01"),
		new VehicleRadioItem(358, "Я гоню быстро", "Morgenshtern, Slava Marlow", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/morgenshtern-slava-marlow-ya-gonyu-bystro.ogg", "01:57"),
		new VehicleRadioItem(359, "skyline ryodan", "shadowraze, jzxdx", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/shadowraze-jzxdx-skyline-ryodan.ogg", "02:01"),
		new VehicleRadioItem(360, "ДОМ (Лондон, Прага, Ницца)", "MORGENSHTERN", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/morgenshtern-dom-london-praga-nitstsa-.ogg", "02:34"),
		new VehicleRadioItem(361, "ICE", "MORGENSHTERN", "https://cdn.trace-rp.com/cef-v2/Sound/assets/sounds/morgenshtern-ice.ogg", "02:06")
	};

	public static void Init(ExtPlayer player)
	{
		ClientEvents.client_vehicleAudio_init(player, EventJson.Of(List.Select((VehicleRadioItem t) => new ClientvehicleAudioInitA0Item
		{
			Id = t.Id,
			Name = t.Name,
			Description = t.Description,
			Url = t.Url,
			Duration = t.Duration
		}).ToList(), JsonDefaults.Apply(new JsonSerializerSettings
		{
			ContractResolver = new CamelCasePropertyNamesContractResolver()
		})));
	}

	public static int ParseDurationMs(string? duration)
	{
		if (string.IsNullOrWhiteSpace(duration))
		{
			return 0;
		}
		string[] array = duration.Trim().Split(':');
		if (array.Length == 2 && int.TryParse(array[0], out var result) && int.TryParse(array[1], out var result2))
		{
			return Math.Max(0, (result * 60 + result2) * 1000);
		}
		if (array.Length == 3 && int.TryParse(array[0], out var result3) && int.TryParse(array[1], out result) && int.TryParse(array[2], out result2))
		{
			return Math.Max(0, (result3 * 3600 + result * 60 + result2) * 1000);
		}
		return 0;
	}

	public static int GetDurationMsByUrl(string url)
	{
		if (string.IsNullOrEmpty(url))
		{
			return 0;
		}
		VehicleRadioItem vehicleRadioItem = List.Find((VehicleRadioItem x) => x.Url == url);
		if (vehicleRadioItem != null)
		{
			return ParseDurationMs(vehicleRadioItem.Duration);
		}
		return 0;
	}

	public static bool HasId(int id)
	{
		return List.Exists((VehicleRadioItem x) => x.Id == id);
	}

	public static List<int> SanitizeFavorites(List<int> ids)
	{
		if (ids == null || ids.Count == 0)
		{
			return new List<int>();
		}
		HashSet<int> hashSet = new HashSet<int>(List.Select((VehicleRadioItem x) => x.Id));
		return ids.Where(hashSet.Contains).Distinct().ToList();
	}

	public static string? GetNextUrl(string? currentUrl, bool favoritesOnly, IReadOnlyList<int>? favoriteIds)
	{
		IEnumerable<VehicleRadioItem> source = List;
		if (favoritesOnly)
		{
			if (favoriteIds == null || favoriteIds.Count == 0)
			{
				return null;
			}
			HashSet<int> set = new HashSet<int>(favoriteIds);
			source = List.Where((VehicleRadioItem x) => set.Contains(x.Id));
		}
		List<VehicleRadioItem> list = source.ToList();
		if (list.Count == 0)
		{
			return null;
		}
		int num = list.FindIndex((VehicleRadioItem x) => x.Url == currentUrl);
		if (num < 0)
		{
			return list[0].Url;
		}
		return list[(num + 1) % list.Count].Url;
	}
}
