#ifndef _CJSON_PROCESS_H_
#define _CJSON_PROCESS_H_

#include "ff.h"
#include <stddef.h>

/* ---- default config file ---- */
#define CFG_DEFAULT_FILE   "sys_config.json"

/* ---- value type ---- */
typedef enum {
    CFG_TYPE_NONE,
    CFG_TYPE_FLOAT,
    CFG_TYPE_INT,
    CFG_TYPE_STRING
} cfg_type_t;

/* ---- generic value ---- */
typedef struct {
    cfg_type_t type;
    union {
        float f;
        int   i;
        char  s[64];
    } u;
} cfg_value_t;

/* accessor macros for cleaner syntax */
#define cfg_f  u.f
#define cfg_i  u.i
#define cfg_s  u.s

/* ---- generic API: pass filename, path, value ---- */

/* read "path" from filename JSON, result in value.
   path examples: "Calibration/STD1"  or  "Setting/location" */
FRESULT cfg_read(const char *filename, const char *path, cfg_value_t *value);

/* write value into filename JSON at path.
   if the file or path objects don't exist, they are created. */
FRESULT cfg_write(const char *filename, const char *path, const cfg_value_t *value);

/* read with default.  If file missing or path not found, *value = *def_val. */
FRESULT cfg_read_default(const char *filename, const char *path,
                         cfg_value_t *value, const cfg_value_t *def_val);

/* ---- convenience macros for the default config file ---- */
#define cfg_read_item(path, value)       cfg_read(CFG_DEFAULT_FILE, path, value)
#define cfg_write_item(path, value)      cfg_write(CFG_DEFAULT_FILE, path, value)
#define cfg_read_item_default(path, v, d) cfg_read_default(CFG_DEFAULT_FILE, path, v, d)

/* ---- legacy types kept for existing callers (will be removed later) ---- */
typedef enum {
    ITEM_STD1,
    ITEM_STD2,
    ITEM_STD3,
    ITEM_STD4,
    ITEM_STD5,
    ITEM_STD6,
    ITEM_STD7,
    ITEM_REAL1,
    ITEM_REAL2,
    ITEM_REAL3,
    ITEM_REAL4,
    ITEM_REAL5,
    ITEM_REAL6,
    ITEM_REAL7,
    ITEM_X0,
    ITEM_Y0,
    ITEM_X1,
    ITEM_Y1,
    ITEM_PROJECT_NO,
    ITEM_DEVICE_ID,
    ITEM_LOCATION,
    ITEM_INSPECTOR
} config_Item_t;

typedef union {
    float        float_value;
    unsigned int uint_value;
    int          int_value;
    char         string_buff[64];
} Item_Value_t;

typedef struct {
    float STD1;
    float STD2;
    float STD3;
    float STD4;
    float STD5;
    float STD6;
    float STD7;
    float REAL1;
    float REAL2;
    float REAL3;
    float REAL4;
    float REAL5;
    float REAL6;
    float REAL7;
    float X0;
    float Y0;
    float X1;
    float Y1;
    char  project_no[32];
    char  device_id[32];
    char  location[32];
    char  inspector[32];
    int   fit_status;
} sys_config_t;

extern sys_config_t sys_config_data;

/* legacy API — reimplemented on top of cfg_read/cfg_write */
FRESULT Read_Config_Item(config_Item_t item, Item_Value_t *value);
FRESULT Write_Config_Item(config_Item_t item, Item_Value_t *value);
/* 一次写入全部线性/分段系数，避免 18 次整文件改写 */
FRESULT Write_Calibration_Config(const float std7[7], const float real7[7],
                                 float x0, float y0, float x1, float y1);
/* Editable device texts stored in a separate file on the SD card. */
#define DEV_INFO_FILE       "dev_info.json"
#define DEV_INFO_STR_SIZE   40
typedef enum {
    DEV_INFO_HOME = 0,
    DEV_INFO_TITLE,
    DEV_INFO_VERSION,
    DEV_INFO_INPUT,
    DEV_INFO_BATTERY,
    DEV_INFO_COPYRIGHT,
    DEV_INFO_COUNT
} dev_info_id_t;
typedef struct {
    char text[DEV_INFO_COUNT][DEV_INFO_STR_SIZE];
} dev_info_t;
/* Missing keys keep the values already in info. */
FRESULT dev_info_read(dev_info_t *info);
FRESULT dev_info_write(const dev_info_t *info);

void    read_ion_calibration_datas(void);
void    cJson_test(void);

#endif
