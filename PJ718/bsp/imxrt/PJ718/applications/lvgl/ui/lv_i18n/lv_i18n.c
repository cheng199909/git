#include "./lv_i18n.h"


#define UNUSED(x) (void)(x)

static inline uint32_t op_n(int32_t val) { return (uint32_t)(val < 0 ? -val : val); }
static inline uint32_t op_i(uint32_t val) { return val; }
// always zero, when decimal part not exists.
static inline uint32_t op_v(uint32_t val) { UNUSED(val); return 0;}
static inline uint32_t op_w(uint32_t val) { UNUSED(val); return 0; }
static inline uint32_t op_f(uint32_t val) { UNUSED(val); return 0; }
static inline uint32_t op_t(uint32_t val) { UNUSED(val); return 0; }

static lv_i18n_phrase_t en_gb_singulars[] = {
    {"Warning val", "Warning Value"},
		{"Peak", "Peak"},
    {"Light", "Light"},
    {"Sound", "Sound"},
    {"Vibration", "Vibration"},
    {"Record", "Record"},
    {"Change Sensor Address", "Change Sensor Address"},
    {"Battery Status", "Battery Status"},
    {"Status", "Status"},
    {"Remain Capacity", "Remain Capacity"},
    {"Voltage", "Voltage"},
    {"Current", "Current"},
    {"Temperature", "Temperature"},
    {"Discharging", "Discharging"},
    {"Charging", "Charging"},
    {"Warning Setting", "Warning Settings"},
    {"Display", "Display"},
    {"Brightness", "Brightness"},
    {"Standby", "Standby"},
    {"Power off", "Power OFF"},
    {"Sensor", "Sensor"},
    {"Serial No.:", "Serial No.:"},
    {"Type:", "Type:"},
    {"Firmware:", "Firmware:"},
    {"Unit:", "Unit:"},
    {"Online Status:", "Online Status:"},
    {"Address:", "Address:"},
    {"User", "User"},
    {"Password", "Password"},
    {"Cancel", "Cancel"},
    {"Time", "Time"},
    {"Wireless", "Wireless"},
    {"LG No.", "LG No."},
    {"Local Add.", "Local Add."},
    {"Power", "Power"},
    {"TG No.", "TG No."},
    {"Target Add.", "Target Add."},
    {"Channel", "Channel"},
    {"Air Speed", "Air Speed"},
    {"OK", "OK"},
    {"Zero Calibration", "Zero Cali."},
    {"Span Calibration", "Span Cali."},
    {"Gas Con", "Gas Con"},
    {"Flowrate", "Flowrate"},
    {"Pipe Pressure", "Pipe Pressure"},
    {"Pressure", "Pressure"},
    {"IR_4tagnew", "IR_4tagnew"},
    {"Cal Gas Con", "Cal Gas Con"},
    {"Manual", "Manual"},
    {"Span Ref", "Span Ref"},
    {"Hour", "Hour"},
    {"Day", "Day"},
    {"Year", "Year"},
    {"Sec", "Sec"},
    {"Min", "Min"},
    {"Month", "Month"},
    {"Peak", "Peak"},
    {"Language", "Language"},
    {"Calibration", "Calibration"},
    {"Login", "Login"},
    {"Theme", "Theme"},
    {"Open", "Open"},
    {"Delete", "Delete"},
    {"Item", "Item"},
    {"Size", "Size"},
    {"Result", "Result"},
    {"Unit", "Unit"},
    {"zero_cal_ok", "Zero Calibration Completed!"},
    {"zero_cal_fail", "Zero Calibration Failed!"},
    {"span_cal_ok", "Span Calibration Completed!"},
    {"span_cal_failed", "Span Calibration Failed!"},
    {"inlet_abnormal", "Please Check Inlet!"},
    {"invalid_input", "Invalid Input"},
    {"low_bat", "Low Battery!"},
    {"set_success", "Set Successfully!"},
    {"set_failed", "Set Failed!"},
    {"Insufficient_memory", "Insufficient Memory!"},
    {"sd_error", "Loading Disk Error!"},
    {"write_error", "File Write Failed!"},
    {"error_code", "Error Code"},
		{"Project_No","Project No."},
		{"DeviceID","DeviceID"},
		{"location", "CheckPoint"},
		{"inspector", "inspector"},
		{"other", "Other"},
		{"sensor_is_not_found", "Sensor Is Not Found!"},
		{"sensor_recovery_completed","Sensor Recovery Completed!"},
		{"sensor_recovery_failed","Sensor Recovery Failed!"},
	  {"std_gas" ,"Std. Gas"},
		{"real_gas","Real"},
		{"unlock"  ,"Unlock"},
		{"correction","Correction"},
		{"Patrol settings","Patrol Settings"},
		
		{"About","About"},
		{"low bat threshold","Low Battery"},
		{"input","Input"},
		{"Li-ion","Li-ion"},
    {NULL, NULL} // End mark
};



static uint8_t en_gb_plural_fn(int32_t num)
{
    uint32_t n = op_n(num); UNUSED(n);
    uint32_t i = op_i(n); UNUSED(i);
    uint32_t v = op_v(n); UNUSED(v);

    if ((i == 1 && v == 0)) return LV_I18N_PLURAL_TYPE_ONE;
    return LV_I18N_PLURAL_TYPE_OTHER;
}

static const lv_i18n_lang_t en_gb_lang = {
    .locale_name = "en-gb",
    .singulars = en_gb_singulars,
    .locale_plural_fn = en_gb_plural_fn
};

static lv_i18n_phrase_t de_singulars[] = {
    {"Warning val", "Alarmschwelle"},
    {"Light", "Licht"},
    {"Sound", "Ton"},
    {"Vibration", "Schwingung"},
    {"Record", "Aufzeichnung"},
    {"Change Sensor Address", "Adresse ändern"},
    {"Battery Status", "Batterie-Status"},
    {"Status", "Status"},
    {"Remain Capacity", "Restleistung"},
    {"Voltage", "Spannung"},
    {"Current", "Strömung"},
    {"Temperature", "Temperatur"},
    {"Discharging", "Absetzend"},
    {"Charging", "Aufladung"},
    {"Setting", "Einstellung"},
    {"Display", "Zeigen"},
    {"Brightness", "Helligkeit"},
    {"Standby", "Ruhezustand"},
    {"Power off", "Herunterfahren"},
    {"Sensor", "Sensor"},
    {"Serial No.:", "Serien-Nr.:"},
    {"Type:", "Art:"},
    {"Firmware:", "Firmware:"},
    {"Unit:", "Einheit:"},
    {"Online Status:", "Online Status:"},
    {"Address:", "Adresse:"},
    {"User", "Benutzer"},
    {"Password", "Passwort"},
    {"Cancel", "Abbrechen"},
    {"Time", "Zeit"},
    {"Wireless", "drahtloses Netzwerk"},
    {"LG No.", "LG No."},
    {"Local Add.", "Lokale Adr."},
    {"Power", "Übertragungsleistung"},
    {"TG No.", "TG No."},
    {"Target Add.", "Zieladresse"},
    {"Channel", "Channel"},
    {"Air Speed", "Fluggeschwindigkeit"},
    {"OK", "OK"},
    {"Zero Calibration", "Nullpunkt-Kalibrierung"},
    {"Span Calibration", "Vollständige Kalibrierung"},
    {"Gas Con", "Gaskonzentration"},
    {"Flowrate", "Durchflussmenge"},
    {"Pipe Pressure", "Rohrdruck"},
    {"Pressure", "Luftdruck"},
    {"IR_4tagnew", "Nullpunktintensität"},
    {"Cal Gas Con", "Standardgaskonzentration"},
    {"Manual", "Manuar"},
    {"Span Ref", "Referenzwert für die Kalibrierung"},
    {"Hour", "Stunde"},
    {"Day", "Tag"},
    {"Year", "Jahr"},
    {"Sec", "Sekunde"},
    {"Min", "Minute"},
    {"Month", "Monat"},
    {"Peak", "Spitzenwert"},
    {"Language", "Sprache"},
    {"Calibration", "Kalibrierung"},
    {"Login", "einloggen"},
    {"Theme", "Thema"},
    {"Open", "offen"},
    {"Delete", "löschen"},
    {"Item", "Artikel"},
    {"Size", "Größe"},
    {"Result", "Ergebnis"},
    {"Unit", "Einheit"},
    {"zero_cal_ok", "Nullkalibrierung abgeschlossen!"},
    {"zero_cal_fail", "Nullkalibrierung fehlgeschlagen!"},
    {"span_cal_ok", "Kalibrierung abgeschlossen!"},
    {"span_cal_failed", "Kalibrierung fehlgeschlagen!"},
    {"inlet_abnormal", "Bitte überprüfen Sie den Einlass!"},
    {"invalid_input", "Ungültige_Eingabe"},
    {"low_bat", "Niedrige Batterie!"},
    {"set_success", "erfolgreich eingestellt!"},
    {"set_failed", "Set fehlgeschlagen!"},
    {"Insufficient_memory", "Unzureichender Lagerraum!"},
    {"sd_error", "Ausnahme beim Laden von SD-Karten!"},
    {"write_error", "Dateischreibfehler!"},
    {"error_code", "Fehlercode"},
		{"temp_control", "Temp. Set"},
    {NULL, NULL} // End mark
};



static uint8_t de_plural_fn(int32_t num)
{
    uint32_t n = op_n(num); UNUSED(n);
    uint32_t i = op_i(n); UNUSED(i);
    uint32_t v = op_v(n); UNUSED(v);

    if ((i == 1 && v == 0)) return LV_I18N_PLURAL_TYPE_ONE;
    return LV_I18N_PLURAL_TYPE_OTHER;
}

static const lv_i18n_lang_t de_lang = {
    .locale_name = "de",
    .singulars = de_singulars,

    .locale_plural_fn = de_plural_fn
};

static lv_i18n_phrase_t es_singulars[] = {
    {"Warning val", "Umbral de alarma"},
    {"Light", "Luces"},
    {"Sound", "Sonido"},
    {"Vibration", "Vibración"},
    {"Record", "Registro"},
    {"Change Sensor Address", "Cambiar la dirección del sensor"},
    {"Battery Status", "Estado de la batería"},
    {"Status", "Estado"},
    {"Remain Capacity", "Electricidad residual"},
    {"Voltage", "Tensión"},
    {"Current", "Corriente eléctrica"},
    {"Temperature", "Temperatura"},
    {"Discharging", "En descarga"},
    {"Charging", "En carga"},
    {"Setting", "Configuración"},
    {"Display", "Mostrar"},
    {"Brightness", "Brillo de la pantalla"},
    {"Standby", "Hibernación"},
    {"Power off", "Apagado"},
    {"Sensor", "Sensores"},
    {"Serial No.:", "Número de serie.:"},
    {"Type:", "Modelo:"},
    {"Firmware:", "Versión de firmware:"},
    {"Unit:", "Unidades:"},
    {"Online Status:", "Estado en línea:"},
    {"Address:", "Dirección:"},
    {"User", "Usuarios"},
    {"Password", "Contraseña"},
    {"Cancel", "Cancelación"},
    {"Time", "Tiempo"},
    {"Wireless", "inalámbrica"},
    {"LG No.", "Número de esta unidad"},
    {"Local Add.", "Dirección local"},
    {"Power", "Potencia de transmisión"},
    {"TG No.", "Número de grupo objetivo"},
    {"Target Add.", "Dirección objetivo"},
    {"Channel", "Canal"},
    {"Air Speed", "Velocidad del aire"},
    {"OK", "OK"},
    {"Zero Calibration", "Calibración cero"},
    {"Span Calibration", "Calibración de rango completo"},
    {"Gas Con", "Concentración de gas"},
    {"Flowrate", "Tráfico"},
    {"Pipe Pressure", "Presión de la tubería"},
    {"Pressure", "Presión atmosférica"},
    {"IR_4tagnew", "Intensidad cero"},
    {"Cal Gas Con", "Concentración de gas estándar"},
    {"Manual", "Manual"},
    {"Span Ref", "Rango completo"},
    {"Hour", "Horas"},
    {"Day", "Día"},
    {"Year", "Año"},
    {"Sec", "Segundos"},
    {"Min", "Puntos"},
    {"Month", "Mes"},
    {"Peak", "Pico"},
    {"Language", "Idiomas"},
    {"Calibration", "Calibración"},
    {"Login", "Iniciar sesión"},
    {"Theme", "Tema"},
    {"Open", "Abrir"},
    {"Delete", "Eliminar"},
    {"Item", "Proyecto"},
    {"Size", "Tamaño"},
    {"Result", "Resultados"},
    {"Unit", "Unidades"},
    {"zero_cal_ok", "Se completa la calibración cero!"},
    {"zero_cal_fail", "Falló la calibración cero!"},
    {"span_cal_ok", "Se completa la calibración del rango completo!"},
    {"span_cal_failed", "Falló la calibración del rango completo!"},
    {"inlet_abnormal", "Admisión anormal!"},
    {"invalid_input", "Entrada no válida!"},
    {"low_bat", "Baja electricidad!"},
    {"set_success", "Configuración exitosa!"},
    {"set_failed", "Falló la configuración!"},
    {"Insufficient_memory", "Espacio de almacenamiento insuficiente!"},
    {"sd_error", "Carga anormal de la tarjeta SD!"},
    {"write_error", "Falló la escritura del archivo!"},
    {"error_code", "Código de error"},
		{"temp_control", "Temp. Config."},
    {NULL, NULL} // End mark
};



static uint8_t es_plural_fn(int32_t num)
{
    uint32_t n = op_n(num); UNUSED(n);
    if ((n == 1)) return LV_I18N_PLURAL_TYPE_ONE;
    return LV_I18N_PLURAL_TYPE_OTHER;
}

static const lv_i18n_lang_t es_lang = {
    .locale_name = "es",
    .singulars = es_singulars,
    .locale_plural_fn = es_plural_fn
};

static lv_i18n_phrase_t fr_singulars[] = {
		  {"Warning val", "Seuil alarme"},  
			{"Peak", "sommet"},
			{"Light", "Lumière"},
			{"Sound", "Son"},  
			{"Vibration", "Vibration"},  
			{"Record", "Enregistrer"},  
			{"Change Sensor Address", "Changer adresse"},  
			{"Battery Status", "Batterie"},  
			{"Status", "Statut"},  
			{"Remain Capacity", "Capacité"},  
			{"Voltage", "Voltage"},  
			{"Current", "Courant"},  
			{"Temperature", "Temp."},
			{"Discharging", "Décharge"},
			{"Charging", "Charge"},  
			{"Warning Setting", "Alarme"},  
			{"Display", "Écran"},  
			{"Brightness", "Luminosité"},  
			{"Standby", "Veille"},  
			{"Power off", "Éteindre"},  
			{"Sensor", "Capteur"},  
			{"Serial No.:", "S/N :"},  
			{"Type:", "Type :"},  
			{"Firmware:", "Firmware :"},  
			{"Unit:", "Unité :"},  
			{"Online Status:", "statut en ligne:"},
			{"Address:", "Adresse :"},  
			{"User", "Utilisateur"},  
			{"Password", "MDP"},  
			{"Cancel", "Annuler"},  
			{"Time", "Heure"},  
			{"Wireless", "Wireless"},  
			{"LG No.", "Groupe local"},  
			{"Local Add.", "Adr. locale"},  
			{"Power", "Puissance"},  
			{"TG No.", "Groupe cible"},  
			{"Target Add.", "Adr. cible"},  
			{"Channel", "Canal"},  
			{"Air Speed", "Vitesse air"},  
			{"OK", "OK"},  
			{"Zero Calibration", "Étal. zéro"},  
			{"Span Calibration", "Étal. pleine"},  
			{"Gas Con", "Gaz"},  
			{"Flowrate", "Débit"},  
			{"Pipe Pressure", "Pression tuyau"},  
			{"Pressure", "Pression"},  
			{"IR_4tagnew", "Zéro IR"},  
			{"Cal Gas Con", "Gaz étalon"},  
			{"Manual", "Manuel"},  
			{"Span Ref", "Valeur étalon"},  
			{"Hour", "H"},  
			{"Day", "J"},  
			{"Year", "A"},  
			{"Sec", "s"},  
			{"Min", "min"},  
			{"Month", "M"},  
			{"Peak", "Pic"},  
			{"Language", "Langue"},  
			{"Calibration", "Étalonnage"},  
			{"Login", "Connexion"},  
			{"Theme", "Thème"},  
			{"Open", "Ouvrir"},  
			{"Delete", "Suppr."},  
			{"Item", "Élément"},  
			{"Size", "Taille"},  
			{"Result", "Résultat"},  
			{"Unit", "Unité"},  
			{"zero_cal_ok", "Étal. zéro OK"},  
			{"zero_cal_fail", "Étal. zéro erreur"},  
			{"span_cal_ok", "Étal. pleine OK"},  
			{"span_cal_failed", "Étal. pleine erreur"},  
			{"inlet_abnormal", "Erreur entrée"},  
			{"invalid_input", "Entrée invalide"},  
			{"low_bat", "Batterie faible"},  
			{"set_success", "Réglage OK"},  
			{"set_failed", "Réglage erreur"},  
			{"Insufficient_memory", "Espace insuffisant"},  
			{"sd_error", "Erreur SD"},  
			{"write_error", "Erreur écriture"},  
			{"error_code", "Code erreur"},  
			{"temp_control", "Temp. Control"},
			{"Project_No", "Élément"},  
			{"DeviceID", "ID"},  
			{"location", "Checkpoint"},  
			{"inspector", "Inspecteur"},  
			{"other", "Autre"},  
			{"sensor_is_not_found", "Capteur absent"},  
			{"sensor_recovery_completed","Capteur réinitialisé"},  
			{"sensor_recovery_failed","Erreur réinit."},  
			{"std_gas", "Gaz standard"},  
			{"real_gas", "Gaz réel"},  
			{"unlock", "Déverrouiller"},  
			{"correction", "Correction"},  
			{"Patrol settings", "Param. inspection"},  
			{"About", "À propos"},  
			{"low bat threshold", "Seuil batterie"},  
			{"input", "Entrée"},  
			{"Li-ion", "Li-ion"},  
      {NULL, NULL} // End mark
};



static uint8_t fr_plural_fn(int32_t num)
{
    uint32_t n = op_n(num); UNUSED(n);
    uint32_t i = op_i(n); UNUSED(i);

    if ((((i == 0) || (i == 1)))) return LV_I18N_PLURAL_TYPE_ONE;
    return LV_I18N_PLURAL_TYPE_OTHER;
}

static const lv_i18n_lang_t fr_lang = {
    .locale_name = "fr",
    .singulars = fr_singulars,
    .locale_plural_fn = fr_plural_fn
};

 

static lv_i18n_phrase_t traditional_zh_singulars[] = {
    {"Warning val", "報警閾值"},
   	{"Peak", "峰值"},
    {"Light", "燈光"},
    {"Sound", "聲音"},
    {"Vibration", "振動"},
    {"Record", "記錄"},
    {"Change Sensor Address", "更改感測器位址"},
    {"Battery Status", "電池狀態"},
    {"Status", "狀態"},
    {"Remain Capacity", "剩餘電量"},
    {"Voltage", "電壓"},
    {"Current", "電流"},
    {"Temperature", "溫度"},
    {"Discharging", "放電中"},
    {"Charging", "充電中"},
    {"Warning Setting", "警報設置"},
    {"Display", "顯示"},
    {"Brightness", "熒幕亮度"},
    {"Standby", "休眠"},
    {"Power off", "關機"},
    {"Sensor", "感測器"},
    {"Serial No.:", "序號.:"},
    {"Type:", "型號:"},
    {"Firmware:", "固件版本:"},
    {"Unit:", "單位:"},
    {"Online Status:", "線上狀態:"},
    {"Address:", "位址:"},
    {"User", "使用者"},
    {"Password", "密碼"},
    {"Cancel", "取消"},
    {"Time", "時間"},
    {"Wireless", "無線"},
    {"LG No.", "本機組號"},
    {"Local Add.", "本機位址"},
    {"Power", "發射功率"},
    {"TG No.", "目標組號"},
    {"Target Add.", "目標位址"},
    {"Channel", "通道"},
    {"Air Speed", "空速"},
    {"OK", "確認"},
    {"Zero Calibration", "零點校準"},
    {"Span Calibration", "滿量程校準"},
    {"Gas Con", "氣體濃度"},
    {"Flowrate", "流量"},
    {"Pipe Pressure", "管路壓力"},
    {"Pressure", "大氣壓"},
    {"IR_4tagnew", "零點強度"},
    {"Cal Gas Con", "標氣濃度"},
    {"Manual", "手     動"},
    {"Span Ref", "校準值"},
    {"Hour", "小時"},
    {"Day", "日"},
    {"Year", "年"},
    {"Sec", "秒"},
    {"Min", "分"},
    {"Month", "月"},
    {"Peak", "峰值"},
    {"Language", "語言"},
    {"Calibration", "校準"},
    {"Login", "登錄"},
    {"Theme", "主題"},
    {"Open", "打開"},
    {"Delete", "刪除"},
    {"Item", "項目"},
    {"Size", "大小"},
    {"Result", "結果"},
    {"Unit", "單位"},
    {"zero_cal_ok", "零點校準完成!"},
    {"zero_cal_fail", "零點校準失敗!"},
    {"span_cal_ok", "滿量程校準完成!"},
    {"span_cal_failed", "滿量程校準失敗!"},
    {"inlet_abnormal", "進氣異常!"},
    {"invalid_input", "無效輸入!"},
    {"low_bat", "低電量!"},
    {"set_success", "設置成功!"},
    {"set_failed", "設置失敗!"},
    {"Insufficient_memory", "存儲空間不足!"},
    {"sd_error", "SD卡載入異常!"},
    {"write_error", "寫入失敗!"},
    {"error_code", "錯誤碼"},
		{"temp_control", "溫度設置"},
		{"Project_No", "項目號"},
		{"DeviceID","設備號"},
		{"location", "檢測點"},
		{"inspector", "巡檢員"},
		{"other", "其他"},
		{"sensor_is_not_found", "未檢測到感測器"},
		{"sensor_recovery_completed","感測器恢復出廠設置成功"},
		{"sensor_recovery_failed","感測器恢復出廠設置失敗"},
		{"std_gas","標氣濃度"},
		{"real_gas","即時濃度"},
		{"unlock","解鎖"},
		{"correction","修正"}, 
		{"Patrol settings","巡檢設置"},
		{"DeviceID","設備號"},
		{"About","關於"},
		{"low bat threshold","低電量閾值"},
		{"input","輸入"},
		{"Li-ion","鋰電池"},
    {NULL, NULL} // End mark
};


static uint8_t traditional_zh_plural_fn(int32_t num)
{
    return LV_I18N_PLURAL_TYPE_OTHER;
}

static const lv_i18n_lang_t traditional_zh_lang = {
    .locale_name = "traditional-zh",
    .singulars = traditional_zh_singulars,
    .locale_plural_fn = traditional_zh_plural_fn
};



static lv_i18n_phrase_t simplify_zh_singulars[] = {
    {"Warning val", "报警阈值"},
		{"Peak", "峰值"},
    {"Light", "灯光"},
    {"Sound", "声音"},
    {"Vibration", "振动"},
    {"Record", "记录"},
    {"Change Sensor Address", "更改传感器地址"},
    {"Battery Status", "电池状态"},
    {"Status", "状态"},
    {"Remain Capacity", "剩余电量"},
    {"Voltage", "电压"},
    {"Current", "电流"},
    {"Temperature", "温度"},
    {"Discharging", "放电中"},
    {"Charging", "充电中"},
    {"Warning Setting", "警报设置"},
    {"Display", "显示"},
    {"Brightness", "屏幕亮度"},
    {"Standby", "休眠"},
    {"Power off", "关机"},
    {"Sensor", "传感器"},
    {"Serial No.:", "序列号.:"},
    {"Type:", "型号:"},
    {"Firmware:", "固件版本:"},
    {"Unit:", "单位:"},
    {"Online Status:", "在线状态:"},
    {"Address:", "地址:"},
    {"User", "用户"},
    {"Password", "密码"},
    {"Cancel", "取消"},
    {"Time", "时间"},
    {"Wireless", "无线"},
    {"LG No.", "本机组号"},
    {"Local Add.", "本机地址"},
    {"Power", "发射功率"},
    {"TG No.", "目标组号"},
    {"Target Add.", "目标地址"},
    {"Channel", "信道"},
    {"Air Speed", "空速"},
    {"OK", "确认"},
    {"Zero Calibration", "零点校准"},
    {"Span Calibration", "满量程校准"},
    {"Gas Con", "气体浓度"},
    {"Flowrate", "流量"},
    {"Pipe Pressure", "管路压力"},
    {"Pressure", "大气压"},
    {"IR_4tagnew", "零点强度"},
    {"Cal Gas Con", "标气浓度"},
    {"Manual", "手     动"},
    {"Span Ref", "校准值"},
    {"Hour", "小时"},
    {"Day", "日"},
    {"Year", "年"},
    {"Sec", "秒"},
    {"Min", "分"},
    {"Month", "月"},
    {"Peak", "峰值"},
    {"Language", "语言"},
    {"Calibration", "校准"},
    {"Login", "登录"},
    {"Theme", "主题"},
    {"Open", "打开"},
    {"Delete", "删除"},
    {"Item", "项目"},
    {"Size", "大小"},
    {"Result", "结果"},
    {"Unit", "单位"},
    {"zero_cal_ok", "零点校准完成!"},
    {"zero_cal_fail", "零点校准失败!"},
    {"span_cal_ok", "满量程校准完成!"},
    {"span_cal_failed", "满量程校准失败!"},
    {"inlet_abnormal", "进气异常!"},
    {"invalid_input", "无效输入!"},
    {"low_bat", "低电量!"},
    {"set_success", "设置成功!"},
    {"set_failed", "设置失败!"},
    {"Insufficient_memory", "存储空间不足!"},
    {"sd_error", "SD加载异常!"},
    {"write_error", "文件写入失败!"},
    {"error_code", "错误码"},
		{"temp_control", "温度设置"},
		{"Project_No", "项目号"},
		{"DeviceID","设备号"},
		{"location", "检测点"},
		{"inspector", "巡检员"},
		{"other", "其他"},
		{"sensor_is_not_found", "未检测到传感器"},
		{"sensor_recovery_completed","传感器恢复出厂设置成功"},
		{"sensor_recovery_failed","传感器恢复出厂设置失败"},
		{"std_gas","标气浓度"},
		{"real_gas","实时浓度"},
		{"unlock","解锁"},
		{"correction","修正"}, 
		{"Patrol settings","巡检设置"},

		{"About","关于"},
		{"low bat threshold","低电量阈值"},
		{"input","输入"},
		{"Li-ion","锂电池"},
    {NULL, NULL} 
};



static uint8_t simplify_zh_plural_fn(int32_t num)
{
    return LV_I18N_PLURAL_TYPE_OTHER;
}


static const lv_i18n_lang_t simplify_zh_lang = {
    .locale_name = "simplify-zh",
    .singulars = simplify_zh_singulars,
    .locale_plural_fn = simplify_zh_plural_fn
};

const lv_i18n_language_pack_t lv_i18n_language_pack[] = {
    &en_gb_lang,
    &de_lang,
    &es_lang,
    &fr_lang,
    &traditional_zh_lang,
	  &simplify_zh_lang,
    NULL // End mark
};

////////////////////////////////////////////////////////////////////////////////


// Internal state
static const lv_i18n_language_pack_t * current_lang_pack;
static const lv_i18n_lang_t * current_lang;


/**
 * Reset internal state. For testing.
 */
void __lv_i18n_reset(void)
{
    current_lang_pack = NULL;
    current_lang = NULL;
}

/**
 * Set the languages for internationalization
 * @param langs pointer to the array of languages. (Last element has to be `NULL`)
 */
int lv_i18n_init(const lv_i18n_language_pack_t * langs)
{
    if(langs == NULL) return -1;
    if(langs[0] == NULL) return -1;

    current_lang_pack = langs;
    current_lang = langs[0];     /*Automatically select the first language*/
    return 0;
}

/**
 * Change the localization (language)
 * @param l_name name of the translation locale to use. E.g. "en-GB"
 */
int lv_i18n_set_locale(const char * l_name)
{
    if(current_lang_pack == NULL) return -1;

    uint16_t i;

    for(i = 0; current_lang_pack[i] != NULL; i++) {
        // Found -> finish
        if(strcmp(current_lang_pack[i]->locale_name, l_name) == 0) {
            current_lang = current_lang_pack[i];
            return 0;
        }
    }

    return -1;
}


static const char * __lv_i18n_get_text_core(lv_i18n_phrase_t * trans, const char * msg_id)
{
    uint16_t i;
    for(i = 0; trans[i].msg_id != NULL; i++) {
        if(strcmp(trans[i].msg_id, msg_id) == 0) {
            /*The msg_id has found. Check the translation*/
            if(trans[i].translation) return trans[i].translation;
        }
    }

    return NULL;
}


/**
 * Get the translation from a message ID
 * @param msg_id message ID
 * @return the translation of `msg_id` on the set local
 */
const char * lv_i18n_get_text(const char * msg_id)
{
    if(current_lang == NULL) return msg_id;

    const lv_i18n_lang_t * lang = current_lang;
    const void * txt;

    // Search in current locale
    if(lang->singulars != NULL) {
        txt = __lv_i18n_get_text_core(lang->singulars, msg_id);
        if (txt != NULL) return txt;
    }

    // Try to fallback
    if(lang == current_lang_pack[0]) return msg_id;
    lang = current_lang_pack[0];

    // Repeat search for default locale
    if(lang->singulars != NULL) {
        txt = __lv_i18n_get_text_core(lang->singulars, msg_id);
        if (txt != NULL) return txt;
    }

    return msg_id;
}

/**
 * Get the translation from a message ID and apply the language's plural rule to get correct form
 * @param msg_id message ID
 * @param num an integer to select the correct plural form
 * @return the translation of `msg_id` on the set local
 */
const char * lv_i18n_get_text_plural(const char * msg_id, int32_t num)
{
    if(current_lang == NULL) return msg_id;

    const lv_i18n_lang_t * lang = current_lang;
    const void * txt;
    lv_i18n_plural_type_t ptype;

    // Search in current locale
    if(lang->locale_plural_fn != NULL) {
        ptype = lang->locale_plural_fn(num);

        if(lang->plurals[ptype] != NULL) {
            txt = __lv_i18n_get_text_core(lang->plurals[ptype], msg_id);
            if (txt != NULL) return txt;
        }
    }

    // Try to fallback
    if(lang == current_lang_pack[0]) return msg_id;
    lang = current_lang_pack[0];

    // Repeat search for default locale
    if(lang->locale_plural_fn != NULL) {
        ptype = lang->locale_plural_fn(num);

        if(lang->plurals[ptype] != NULL) {
            txt = __lv_i18n_get_text_core(lang->plurals[ptype], msg_id);
            if (txt != NULL) return txt;
        }
    }

    return msg_id;
}

/**
 * Get the name of the currently used locale.
 * @return name of the currently used locale. E.g. "en-GB"
 */
const char * lv_i18n_get_current_locale(void)
{
    if(!current_lang) return NULL;
    return current_lang->locale_name;
}
