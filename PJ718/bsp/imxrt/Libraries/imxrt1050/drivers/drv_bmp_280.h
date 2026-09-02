#ifndef _BMP_280_H
#define _BMP_280_H

/**
 * working mode settings
 */
typedef enum power
{
		Sleep_mode =  0x00,
	  Forced_mode = 0x01,
	  Normal_mode = 0x03,
}Power_Mode_t;

/**
 * temperature oversampling settings
 */
typedef enum osrs_t
{
		osrs_t_sikp  = 0x00,
	  osrs_t_16bit = 0x01,
	  osrs_t_17bit = 0x02,
	  osrs_t_18bit = 0x03,
	  osrs_t_19bit = 0x04,
	  osrs_t_20bit = 0x05,
}BMP280_temperature_Oversampling;


/**
 * Filter settings
 */
typedef enum {
    BMP280_FILTER_OFF = 0,
    BMP280_FILTER_2   = 1,
    BMP280_FILTER_4   = 2,
    BMP280_FILTER_8   = 3,
    BMP280_FILTER_16  = 4
} BMP280_Filter;

/**
 * Pressure oversampling settings
 */
typedef enum {
    BMP280_SKIPPED = 0,          /* no measurement  */
    BMP280_ULTRA_LOW_POWER = 1,  /* oversampling x1 */
    BMP280_LOW_POWER = 2,        /* oversampling x2 */
    BMP280_STANDARD = 3,         /* oversampling x4 */
    BMP280_HIGH_RES = 4,         /* oversampling x8 */
    BMP280_ULTRA_HIGH_RES = 5    /* oversampling x16 */
} BMP280_Pressure_Oversampling;

/**
 * Stand by time between measurements in normal mode
 */
typedef enum {
    BMP280_STANDBY_05 = 0,      /* stand by time 0.5ms */
    BMP280_STANDBY_62 = 1,      /* stand by time 62.5ms */
    BMP280_STANDBY_125 = 2,     /* stand by time 125ms */
    BMP280_STANDBY_250 = 3,     /* stand by time 250ms */
    BMP280_STANDBY_500 = 4,     /* stand by time 500ms */
    BMP280_STANDBY_1000 = 5,    /* stand by time 1s */
    BMP280_STANDBY_2000 = 6,    /* stand by time 2s BMP280, 10ms BME280 */
    BMP280_STANDBY_4000 = 7,    /* stand by time 4s BMP280, 20ms BME280 */
} BMP280_StandbyTime;


#define CHIP_DEFAULT_ID 0x58
#define RESET_VAL       0xB6
#define OPS_READ        ((0x76<<1)|0x01)
#define OPS_WIRTE       ((0x76<<1)|0x00)
#define BMP280_I2C_ADDR 0x76           //SDO connect to GND result in slave address 0x76, to VCC the address will be 0x77
#define CHIP_ID_REG     0xD0            //fixed value:0x58
#define CHIP_RESET_REG  0xE0            //write 0xB6 to reset
#define CHIP_STATUS_REG 0xF3            //Bit3: 1:converting,0:data transfterred to data reg; Bit0:1:copying,0:copy is done
#define CTRL_MEAS_REG   0xF4            //Bit1,0: mode,  Bit4,3,2:osr_p[2:0]  , Bit7,6,5:osrs_t[2:0]        
#define CHIP_CONFIG_REG 0xF5            //

#define PRESS_MSB_REG   0xF7
#define PRESS_LSB_REG   0xF8
#define PRESS_XLSB_REG  0xF9

#define TEMP_MSB_REG    0xFA
#define TEMP_LSB_REG    0xFB
#define TEMP_XLSB_REG   0xFC     
#define CALIB_START_REG 0x88            //24个，每两个字节组成一个字


typedef signed int              t_fine;
typedef long signed int         BMP280_S32_t;
typedef long unsigned int       BMP280_U32_t;
typedef long long signed int    BMP280_S64_t;



typedef struct cal_para
{
	unsigned short dig_T1;
	signed short   dig_T2;
	signed short   dig_T3;
	unsigned short dig_P1;
	signed short   dig_P2;
	signed short   dig_P3;
	signed short   dig_P4;
	signed short   dig_P5;
	signed short   dig_P6;
	signed short   dig_P7;
	signed short   dig_P8;
	signed short   dig_P9;
}cal_para_t;




typedef struct bmp280
{
	float true_temp;
	float true_pressure_Pa;
	float true_pressure_bar;
	float true_pressure_KPa;
	float true_pressure_hPa;
	float true_pressure_mar;
}BMP280_TypeDef_t;


#endif
