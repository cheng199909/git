#include "cJSON_process.h"
#include "cJSON.h"
#include "ff.h"
#include <stdlib.h>
#include <string.h>
#include <rtthread.h>
#include "parameter.h"

#define JSON_BUFFER_SIZE  8192
#define JSON_TEMP_PATH    "sys_config_temp.json"
#define MAX_PATH_DEPTH    8

static char  json_buffer[JSON_BUFFER_SIZE];
static char  json_temp_buffer[JSON_BUFFER_SIZE];
sys_config_t sys_config_data;

static rt_mutex_t g_json_mutex = RT_NULL;

static cJSON *navigate_to(cJSON *root, const char *parent_path, int create);

static void json_lock(void)
{
    if (g_json_mutex == RT_NULL)
        g_json_mutex = rt_mutex_create("json", RT_IPC_FLAG_FIFO);
    if (g_json_mutex)
        rt_mutex_take(g_json_mutex, RT_WAITING_FOREVER);
}

static void json_unlock(void)
{
    if (g_json_mutex)
        rt_mutex_release(g_json_mutex);
}

/* ===================================================================
 *  internal helpers — filename-aware, generic
 * =================================================================== */

/* read file → parse → return cJSON root (caller must cJSON_Delete it) */
static cJSON *json_read(const char *filename)
{
    FIL     file;
    UINT    bytes_read;
    FSIZE_t file_size;
    FRESULT res;
    cJSON  *root = NULL;

    if (f_stat(filename, NULL) != FR_OK)
        return NULL;

    res = f_open(&file, filename, FA_READ);
    if (res != FR_OK) return NULL;

    file_size = f_size(&file);
    if (file_size == 0 || file_size >= JSON_BUFFER_SIZE - 1)
    {
        f_close(&file);
        if (file_size >= JSON_BUFFER_SIZE - 1)
            rt_kprintf("[json] file %s too large (%d > %d)\n", filename, (int)file_size, JSON_BUFFER_SIZE - 1);
        return NULL;
    }

    memset(json_buffer, 0, JSON_BUFFER_SIZE);
    res = f_read(&file, json_buffer, file_size, &bytes_read);
    f_close(&file);

    if (res != FR_OK || bytes_read != file_size)
        return NULL;

    json_buffer[bytes_read] = '\0';
    root = cJSON_Parse(json_buffer);
    if (root == NULL)
    {
        rt_kprintf("[json] parse fail %s len=%d\n", filename, (int)bytes_read);
    }
    return root;
}

/* 先写临时文件再 rename，避免 FA_CREATE_ALWAYS 先截断导致只剩半份 JSON */
static FRESULT json_write(const char *filename, cJSON *root)
{
    FIL    file;
    char  *js = NULL;
    UINT   bytes_written;
    size_t json_len;
    FRESULT res;
    uint8_t skip;

    skip = 0U;
    res = FR_OK;
    if (UsbMsc_HostOn() != 0U)
    {
        skip = 1U;
        res = FR_NOT_ENABLED;
    }
    if (skip == 0U)
    {
        FatFs_NeedFs();
        if (FatFs_IsMounted() == 0U)
        {
            skip = 1U;
            res = FR_NOT_ENABLED;
        }
    }
    if (skip != 0U)
    {
        return res;
    }

    if (!root) return FR_INVALID_PARAMETER;

    js = cJSON_PrintUnformatted(root);
    if (!js) return FR_DISK_ERR;

    json_len = strlen(js);
    if (json_len >= JSON_BUFFER_SIZE - 1)
    {
        rt_kprintf("[json] write too large (%d >= %d)\n",
                   (int)json_len, JSON_BUFFER_SIZE - 1);
        free(js);
        return FR_DISK_ERR;
    }

    (void)f_unlink(JSON_TEMP_PATH);
    res = f_open(&file, JSON_TEMP_PATH, FA_WRITE | FA_CREATE_ALWAYS);
    if (res != FR_OK)
    {
        free(js);
        rt_kprintf("[json] open temp fail %d\n", (int)res);
        return res;
    }

    res = f_write(&file, js, json_len, &bytes_written);
    if ((res == FR_OK) && (bytes_written == json_len))
    {
        (void)f_sync(&file);
    }
    f_close(&file);

    if ((res != FR_OK) || (bytes_written != json_len))
    {
        (void)f_unlink(JSON_TEMP_PATH);
        free(js);
        rt_kprintf("[json] write fail res=%d wrote=%u/%d\n",
                   (int)res, (unsigned int)bytes_written, (int)json_len);
        return FR_DISK_ERR;
    }

    /* 替换正式文件：旧文件可删则删，再 rename */
    (void)f_unlink(filename);
    res = f_rename(JSON_TEMP_PATH, filename);
    if (res != FR_OK)
    {
        /* rename 失败时直接落到目标文件，仍尽量 f_sync */
        res = f_open(&file, filename, FA_WRITE | FA_CREATE_ALWAYS);
        if (res == FR_OK)
        {
            res = f_write(&file, js, json_len, &bytes_written);
            if ((res == FR_OK) && (bytes_written == json_len))
            {
                (void)f_sync(&file);
            }
            f_close(&file);
            (void)f_unlink(JSON_TEMP_PATH);
        }
        if ((res != FR_OK) || (bytes_written != json_len))
        {
            free(js);
            rt_kprintf("[json] replace fail %d\n", (int)res);
            return FR_DISK_ERR;
        }
    }

    free(js);
    rt_kprintf("[json] write ok %s len=%d\n", filename, (int)json_len);
    return FR_OK;
}

/* 在已打开的 root 上设置 Calibration/xxx 浮点 */
static void cal_set_float(cJSON *root, const char *key, float f)
{
    cJSON *parent;
    cJSON *item;

    parent = navigate_to(root, "Calibration", 1);
    if (parent == NULL)
    {
        return;
    }
    item = cJSON_GetObjectItem(parent, key);
    if ((item != NULL) && (!cJSON_IsNumber(item)))
    {
        cJSON_DeleteItemFromObject(parent, key);
        item = NULL;
    }
    if (item != NULL)
    {
        cJSON_SetNumberValue(item, (double)f);
    }
    else
    {
        cJSON_AddNumberToObject(parent, key, (double)f);
    }
}

/* split path "a/b/c" → parent path "a/b" and key "c" (destructive to buf) */
static void path_split(char *buf, char **parent_path, const char **key)
{
    char *last = NULL;
    char *p    = buf;

    while (*p)
    {
        if (*p == '/') last = p;
        p++;
    }

    if (last)
    {
        *last        = '\0';
        *parent_path = buf;
        *key         = last + 1;
    }
    else
    {
        *parent_path = NULL;
        *key         = buf;
    }
}

/* navigate to (or create) the object at parent_path under root */
static cJSON *navigate_to(cJSON *root, const char *parent_path, int create)
{
    if (!parent_path || !*parent_path) return root;

    char  work[128];
    cJSON *cur = root;
    strncpy(work, parent_path, sizeof(work) - 1);
    work[sizeof(work) - 1] = '\0';

    char *p   = work;
    char *seg = work;
    int depth = 0;

    while (seg && *seg)
    {
        if (++depth > MAX_PATH_DEPTH)
        {
            rt_kprintf("[json] path depth exceeds %d\n", MAX_PATH_DEPTH);
            return NULL;
        }

        /* find next '/' or end */
        p = seg;
        while (*p && *p != '/') p++;

        if (*p == '/')
        {
            *p  = '\0';
            p++;
        }

        cJSON *child = cJSON_GetObjectItem(cur, seg);
        if (!child)
        {
            if (!create) return NULL;
            child = cJSON_CreateObject();
            cJSON_AddItemToObject(cur, seg, child);
        }
        cur = child;
        seg = (*p) ? p : NULL;
    }
    return cur;
}

/* fill cJSON with value data */
static void json_set_value(cJSON *item, const cfg_value_t *value)
{
    switch (value->type)
    {
    case CFG_TYPE_FLOAT:
        cJSON_SetNumberValue(item, value->u.f);
        break;
    case CFG_TYPE_INT:
        cJSON_SetNumberValue(item, value->u.i);
        break;
    case CFG_TYPE_STRING:
        cJSON_SetValuestring(item, value->u.s);
        break;
    default:
        break;
    }
}

/* extract value from cJSON into cfg_value_t */
static void json_get_value(cJSON *item, cfg_value_t *value)
{
    if (!item)
    {
        value->type = CFG_TYPE_NONE;
        return;
    }

    if (cJSON_IsString(item))
    {
        value->type = CFG_TYPE_STRING;
        strncpy(value->u.s, item->valuestring, sizeof(value->u.s) - 1);
        value->u.s[sizeof(value->u.s) - 1] = '\0';
    }
    else if (cJSON_IsNumber(item))
    {
        /* heuristic: if the value is a round integer fit, treat as int */
        double d = item->valuedouble;
        if (d == (double)(int)d && d >= -2147483648.0 && d <= 2147483647.0)
        {
            value->type = CFG_TYPE_INT;
            value->u.i    = (int)d;
        }
        else
        {
            value->type = CFG_TYPE_FLOAT;
            value->u.f    = (float)d;
        }
    }
    else
    {
        value->type = CFG_TYPE_NONE;
    }
}

/* ===================================================================
 *  public generic API
 * =================================================================== */

FRESULT cfg_read(const char *filename, const char *path, cfg_value_t *value)
{
    if (!filename || !path || !value) return FR_INVALID_PARAMETER;

    json_lock();

    cJSON *root = json_read(filename);
    if (!root) { json_unlock(); return FR_NO_FILE; }

    char   work[128];
    const char *key    = NULL;
    char  *parent_path = NULL;

    strncpy(work, path, sizeof(work) - 1);
    work[sizeof(work) - 1] = '\0';
    path_split(work, &parent_path, &key);

    cJSON *parent = navigate_to(root, parent_path, 0);
    if (!parent)
    {
        cJSON_Delete(root);
        json_unlock();
        return FR_INVALID_PARAMETER;
    }

    cJSON *item = cJSON_GetObjectItem(parent, key);
    if (!item)
    {
        cJSON_Delete(root);
        json_unlock();
        return FR_INVALID_PARAMETER;
    }

    json_get_value(item, value);
    cJSON_Delete(root);
    json_unlock();
    return FR_OK;
}

FRESULT cfg_write(const char *filename, const char *path, const cfg_value_t *value)
{
    if (!filename || !path || !value) return FR_INVALID_PARAMETER;

    json_lock();

    cJSON *root = json_read(filename);
    if (!root)
    {
        root = cJSON_CreateObject();
        if (!root) { json_unlock(); return FR_DISK_ERR; }
    }

    char   work[128];
    const char *key    = NULL;
    char  *parent_path = NULL;

    strncpy(work, path, sizeof(work) - 1);
    work[sizeof(work) - 1] = '\0';
    path_split(work, &parent_path, &key);

    cJSON *parent = navigate_to(root, parent_path, 1);
    cJSON *item;
    FRESULT res;

    if (parent == NULL)
    {
        cJSON_Delete(root);
        json_unlock();
        return FR_DISK_ERR;
    }

    item = cJSON_GetObjectItem(parent, key);
    if (item != NULL)
    {
        /* 旧节点若非 Number，先删再建，避免 SetNumber 写不进去 */
        if ((value->type == CFG_TYPE_FLOAT) || (value->type == CFG_TYPE_INT))
        {
            if (!cJSON_IsNumber(item))
            {
                cJSON_DeleteItemFromObject(parent, key);
                item = NULL;
            }
        }
    }

    if (item != NULL)
    {
        json_set_value(item, value);
    }
    else
    {
        switch (value->type)
        {
        case CFG_TYPE_FLOAT:
        case CFG_TYPE_INT:
            cJSON_AddNumberToObject(parent, key,
                (value->type == CFG_TYPE_INT) ? (double)value->u.i : (double)value->u.f);
            break;
        case CFG_TYPE_STRING:
            cJSON_AddStringToObject(parent, key, value->u.s);
            break;
        default:
            break;
        }
    }

    res = json_write(filename, root);
    cJSON_Delete(root);
    json_unlock();
    return res;
}

FRESULT cfg_read_default(const char *filename, const char *path,
                         cfg_value_t *value, const cfg_value_t *def_val)
{
    FRESULT res = cfg_read(filename, path, value);
    if (res != FR_OK && def_val)
    {
        *value = *def_val;
        return FR_OK;
    }
    return res;
}

/* ===================================================================
 *  legacy wrappers (keep existing callers working)
 * =================================================================== */

static const char *item_path_map(config_Item_t item, cfg_type_t *type)
{
    switch (item)
    {
    case ITEM_STD1:     *type = CFG_TYPE_FLOAT;  return "Calibration/STD1";
    case ITEM_STD2:     *type = CFG_TYPE_FLOAT;  return "Calibration/STD2";
    case ITEM_STD3:     *type = CFG_TYPE_FLOAT;  return "Calibration/STD3";
    case ITEM_STD4:     *type = CFG_TYPE_FLOAT;  return "Calibration/STD4";
    case ITEM_STD5:     *type = CFG_TYPE_FLOAT;  return "Calibration/STD5";
    case ITEM_STD6:     *type = CFG_TYPE_FLOAT;  return "Calibration/STD6";
    case ITEM_STD7:     *type = CFG_TYPE_FLOAT;  return "Calibration/STD7";
    case ITEM_REAL1:    *type = CFG_TYPE_FLOAT;  return "Calibration/REAL1";
    case ITEM_REAL2:    *type = CFG_TYPE_FLOAT;  return "Calibration/REAL2";
    case ITEM_REAL3:    *type = CFG_TYPE_FLOAT;  return "Calibration/REAL3";
    case ITEM_REAL4:    *type = CFG_TYPE_FLOAT;  return "Calibration/REAL4";
    case ITEM_REAL5:    *type = CFG_TYPE_FLOAT;  return "Calibration/REAL5";
    case ITEM_REAL6:    *type = CFG_TYPE_FLOAT;  return "Calibration/REAL6";
    case ITEM_REAL7:    *type = CFG_TYPE_FLOAT;  return "Calibration/REAL7";
    case ITEM_X0:       *type = CFG_TYPE_FLOAT;  return "Calibration/X0";
    case ITEM_Y0:       *type = CFG_TYPE_FLOAT;  return "Calibration/Y0";
    case ITEM_X1:       *type = CFG_TYPE_FLOAT;  return "Calibration/X1";
    case ITEM_Y1:       *type = CFG_TYPE_FLOAT;  return "Calibration/Y1";
    case ITEM_PROJECT_NO:   *type = CFG_TYPE_STRING; return "Setting/Project_No.";
    case ITEM_DEVICE_ID:    *type = CFG_TYPE_STRING; return "Setting/Device_ID";
    case ITEM_LOCATION:     *type = CFG_TYPE_STRING; return "Setting/location";
    case ITEM_INSPECTOR:    *type = CFG_TYPE_STRING; return "Setting/inspector";
    default:            *type = CFG_TYPE_NONE;   return NULL;
    }
}

static const cfg_value_t *item_default_val(config_Item_t item)
{
    /* 分段默认与 data_process.c 中 correction_50_ppm_data 一致（单位映射） */
    static const cfg_value_t defs[] = {
        [ITEM_STD1]     = { CFG_TYPE_FLOAT, .u.f = 0.0f },
        [ITEM_STD2]     = { CFG_TYPE_FLOAT, .u.f = 0.5f },
        [ITEM_STD3]     = { CFG_TYPE_FLOAT, .u.f = 1.0f },
        [ITEM_STD4]     = { CFG_TYPE_FLOAT, .u.f = 5.0f },
        [ITEM_STD5]     = { CFG_TYPE_FLOAT, .u.f = 10.0f },
        [ITEM_STD6]     = { CFG_TYPE_FLOAT, .u.f = 20.0f },
        [ITEM_STD7]     = { CFG_TYPE_FLOAT, .u.f = 50.0f },
        [ITEM_REAL1]    = { CFG_TYPE_FLOAT, .u.f = 0.0f },
        [ITEM_REAL2]    = { CFG_TYPE_FLOAT, .u.f = 0.5f },
        [ITEM_REAL3]    = { CFG_TYPE_FLOAT, .u.f = 1.0f },
        [ITEM_REAL4]    = { CFG_TYPE_FLOAT, .u.f = 5.0f },
        [ITEM_REAL5]    = { CFG_TYPE_FLOAT, .u.f = 10.0f },
        [ITEM_REAL6]    = { CFG_TYPE_FLOAT, .u.f = 20.0f },
        [ITEM_REAL7]    = { CFG_TYPE_FLOAT, .u.f = 50.0f },
        [ITEM_X0]       = { CFG_TYPE_FLOAT, .u.f = 0.0f },
        [ITEM_Y0]       = { CFG_TYPE_FLOAT, .u.f = 0.0f },
        [ITEM_X1]       = { CFG_TYPE_FLOAT, .u.f = 0.0f },
        [ITEM_Y1]       = { CFG_TYPE_FLOAT, .u.f = 0.0f },
        [ITEM_PROJECT_NO]   = { CFG_TYPE_STRING, .u.s = "001" },
        [ITEM_DEVICE_ID]    = { CFG_TYPE_STRING, .u.s = "DEV0001" },
        [ITEM_LOCATION]     = { CFG_TYPE_STRING, .u.s = "shanghai" },
        [ITEM_INSPECTOR]    = { CFG_TYPE_STRING, .u.s = "joe" },
    };
    if (item >= sizeof(defs) / sizeof(defs[0])) return NULL;
    return &defs[item];
}

FRESULT Read_Config_Item(config_Item_t item, Item_Value_t *value)
{
    if (!value) return FR_INVALID_PARAMETER;
    memset(value, 0, sizeof(Item_Value_t));
    cfg_type_t type;
    const char *path = item_path_map(item, &type);
    if (!path) return FR_INVALID_PARAMETER;

    cfg_value_t v;
    FRESULT res = cfg_read(CFG_DEFAULT_FILE, path, &v);

    if (res != FR_OK)
    {
        const cfg_value_t *d = item_default_val(item);
        if (d == NULL)
        {
            return res;
        }
        v = *d;
        /* 用默认值填充，但对调用方仍返回失败，避免误当成“已从文件读到” */
        switch (type)
        {
        case CFG_TYPE_FLOAT:
            value->float_value = v.u.f;
            break;
        case CFG_TYPE_INT:
            value->int_value = v.u.i;
            break;
        case CFG_TYPE_STRING:
            memset(value->string_buff, 0, sizeof(value->string_buff));
            strncpy(value->string_buff, v.u.s, sizeof(value->string_buff) - 1U);
            break;
        default:
            break;
        }
        return res;
    }

    switch (type)
    {
    case CFG_TYPE_FLOAT:
        value->float_value = (v.type == CFG_TYPE_NONE) ? 0.0f
            : (v.type == CFG_TYPE_INT ? (float)v.u.i : v.u.f);
        break;
    case CFG_TYPE_INT:
        value->int_value = (v.type == CFG_TYPE_INT) ? v.u.i : (int)(v.u.f);
        break;
    case CFG_TYPE_STRING:
        memset(value->string_buff, 0, sizeof(value->string_buff));
        if (v.type == CFG_TYPE_STRING)
            strncpy(value->string_buff, v.u.s, sizeof(value->string_buff) - 1);
        break;
    default: break;
    }
    return FR_OK;
}

FRESULT Write_Config_Item(config_Item_t item, Item_Value_t *value)
{
    if (!value) return FR_INVALID_PARAMETER;

    cfg_type_t type;
    const char *path = item_path_map(item, &type);
    if (!path) return FR_INVALID_PARAMETER;

    cfg_value_t v;
    v.type = type;
    switch (type)
    {
    case CFG_TYPE_FLOAT:
        v.u.f = value->float_value;
        break;
    case CFG_TYPE_INT:
        v.u.i = value->int_value;
        break;
    case CFG_TYPE_STRING:
    {
        int i, j, truncated;
        for (i = 0, j = 0, truncated = 0; value->string_buff[i] && j < sizeof(v.u.s) - 1; i++)
        {
            if ((unsigned char)value->string_buff[i] >= 0x20 &&
                (unsigned char)value->string_buff[i] <= 0x7E)
                v.u.s[j++] = value->string_buff[i];
            else
                truncated = 1;
        }
        if (value->string_buff[i] || truncated)
            rt_kprintf("[json] string truncated for item %d\n", item);
        v.u.s[j] = '\0';
        break;
    }
    default: return FR_INVALID_PARAMETER;
    }

    return cfg_write(CFG_DEFAULT_FILE, path, &v);
}

FRESULT Write_Calibration_Config(const float std7[7], const float real7[7],
                                 float x0, float y0, float x1, float y1)
{
    static const char *std_keys[7] = {
        "STD1", "STD2", "STD3", "STD4", "STD5", "STD6", "STD7"
    };
    static const char *real_keys[7] = {
        "REAL1", "REAL2", "REAL3", "REAL4", "REAL5", "REAL6", "REAL7"
    };
    cJSON *root;
    FRESULT res;
    int i;
    cfg_value_t vcheck;

    if ((std7 == NULL) || (real7 == NULL))
    {
        return FR_INVALID_PARAMETER;
    }

    json_lock();

    root = json_read(CFG_DEFAULT_FILE);
    if (root == NULL)
    {
        root = cJSON_CreateObject();
        if (root == NULL)
        {
            json_unlock();
            return FR_DISK_ERR;
        }
    }

    for (i = 0; i < 7; i++)
    {
        cal_set_float(root, std_keys[i], std7[i]);
        cal_set_float(root, real_keys[i], real7[i]);
    }
    cal_set_float(root, "X0", x0);
    cal_set_float(root, "Y0", y0);
    cal_set_float(root, "X1", x1);
    cal_set_float(root, "Y1", y1);

    res = json_write(CFG_DEFAULT_FILE, root);
    cJSON_Delete(root);
    json_unlock();

    if (res != FR_OK)
    {
        rt_kprintf("[cfg] calibration save FAIL %d\n", (int)res);
        return res;
    }

    /* 读回校验 */
    if (cfg_read(CFG_DEFAULT_FILE, "Calibration/X0", &vcheck) == FR_OK)
    {
        rt_kprintf("[cfg] calibration saved OK, verify X0=%.3f STD1=%.2f\n",
                   (double)vcheck.u.f, (double)std7[0]);
    }
    else
    {
        rt_kprintf("[cfg] saved but verify read FAIL\n");
        res = FR_DISK_ERR;
    }

    return res;
}

static const char *const s_dev_info_keys[DEV_INFO_COUNT] = {
    "Home", "Title", "Version", "Input", "Battery", "Copyright"
};

/* Read all device texts in one pass. */
FRESULT dev_info_read(dev_info_t *info)
{
    cJSON *root;
    cJSON *item;
    int i;

    if (info == NULL)
    {
        return FR_INVALID_PARAMETER;
    }
    json_lock();
    root = json_read(DEV_INFO_FILE);
    if (root == NULL)
    {
        json_unlock();
        return FR_NO_FILE;
    }
    for (i = 0; i < DEV_INFO_COUNT; i++)
    {
        item = cJSON_GetObjectItem(root, s_dev_info_keys[i]);
        if (cJSON_IsString(item) && (item->valuestring != NULL))
        {
            strncpy(info->text[i], item->valuestring, DEV_INFO_STR_SIZE - 1);
            info->text[i][DEV_INFO_STR_SIZE - 1] = '\0';
        }
    }
    cJSON_Delete(root);
    json_unlock();
    return FR_OK;
}

/* Write all device texts in one pass. */
FRESULT dev_info_write(const dev_info_t *info)
{
    cJSON *root;
    FRESULT res = FR_OK;
    int i;

    if (info == NULL)
    {
        return FR_INVALID_PARAMETER;
    }
    root = cJSON_CreateObject();
    if (root == NULL)
    {
        return FR_DISK_ERR;
    }
    for (i = 0; i < DEV_INFO_COUNT; i++)
    {
        if (cJSON_AddStringToObject(root, s_dev_info_keys[i], info->text[i]) == NULL)
        {
            res = FR_DISK_ERR;
        }
    }
    if (res == FR_OK)
    {
        json_lock();
        res = json_write(DEV_INFO_FILE, root);
        json_unlock();
    }
    cJSON_Delete(root);
    return res;
}

/* ===================================================================
 *  batch helpers & test
 * =================================================================== */

typedef struct {
    const char *path;
    float      *float_dest;
    char       *str_dest;
    size_t      str_size;
} cfg_batch_entry_t;

static int cfg_read_batch(const char *filename, const cfg_batch_entry_t *entries, int count)
{
    json_lock();
    cJSON *root = json_read(filename);
    if (!root) { json_unlock(); return -1; }

    for (int i = 0; i < count; i++)
    {
        const cfg_batch_entry_t *e = &entries[i];
        char   work[128];
        const char *key    = NULL;
        char  *parent_path = NULL;

        strncpy(work, e->path, sizeof(work) - 1);
        work[sizeof(work) - 1] = '\0';
        path_split(work, &parent_path, &key);

        cJSON *parent = navigate_to(root, parent_path, 0);
        if (!parent) continue;

        cJSON *item = cJSON_GetObjectItem(parent, key);
        if (!item) continue;

        if (e->float_dest)
        {
            if (cJSON_IsNumber(item))
            {
                double d = item->valuedouble;
                *e->float_dest = (float)d;
            }
            else if (cJSON_IsString(item))
            {
                *e->float_dest = (float)atof(item->valuestring);
            }
        }
        if (e->str_dest && cJSON_IsString(item))
        {
            strncpy(e->str_dest, item->valuestring, e->str_size - 1);
            e->str_dest[e->str_size - 1] = '\0';
        }
    }

    cJSON_Delete(root);
    json_unlock();
    return 0;
}

void read_ion_calibration_datas(void)
{
    cfg_batch_entry_t batch[] = {
        {"Calibration/STD1",    &sys_config_data.STD1,    NULL, 0},
        {"Calibration/STD2",    &sys_config_data.STD2,    NULL, 0},
        {"Calibration/STD3",    &sys_config_data.STD3,    NULL, 0},
        {"Calibration/STD4",    &sys_config_data.STD4,    NULL, 0},
        {"Calibration/STD5",    &sys_config_data.STD5,    NULL, 0},
        {"Calibration/STD6",    &sys_config_data.STD6,    NULL, 0},
        {"Calibration/STD7",    &sys_config_data.STD7,    NULL, 0},
        {"Calibration/REAL1",   &sys_config_data.REAL1,   NULL, 0},
        {"Calibration/REAL2",   &sys_config_data.REAL2,   NULL, 0},
        {"Calibration/REAL3",   &sys_config_data.REAL3,   NULL, 0},
        {"Calibration/REAL4",   &sys_config_data.REAL4,   NULL, 0},
        {"Calibration/REAL5",   &sys_config_data.REAL5,   NULL, 0},
        {"Calibration/REAL6",   &sys_config_data.REAL6,   NULL, 0},
        {"Calibration/REAL7",   &sys_config_data.REAL7,   NULL, 0},
        {"Calibration/X0",      &sys_config_data.X0,      NULL, 0},
        {"Calibration/Y0",      &sys_config_data.Y0,      NULL, 0},
        {"Calibration/X1",      &sys_config_data.X1,      NULL, 0},
        {"Calibration/Y1",      &sys_config_data.Y1,      NULL, 0},
        {"Setting/location",    NULL, sys_config_data.location,    sizeof(sys_config_data.location)},
        {"Setting/inspector",   NULL, sys_config_data.inspector,   sizeof(sys_config_data.inspector)},
        {"Setting/Project_No.", NULL, sys_config_data.project_no,  sizeof(sys_config_data.project_no)},
        {"Setting/Device_ID",   NULL, sys_config_data.device_id,   sizeof(sys_config_data.device_id)},
    };

    int ret = cfg_read_batch(CFG_DEFAULT_FILE, batch, sizeof(batch) / sizeof(batch[0]));
    sys_config_data.fit_status = (ret == 0) ? 1 : 0;

    rt_kprintf("STD1:%.2f STD2:%.2f STD3:%.2f STD4:%.2f STD5:%.2f STD6:%.2f STD7:%.2f "
               "REAL1:%.2f REAL2:%.2f REAL3:%.2f REAL4:%.2f REAL5:%.2f REAL6:%.2f REAL7:%.2f "
               "X0:%.2f Y0:%.2f X1:%.2f Y1:%.2f "
               "loc:%s insp:%s proj:%s dev:%s\n",
               sys_config_data.STD1, sys_config_data.STD2, sys_config_data.STD3,
               sys_config_data.STD4, sys_config_data.STD5, sys_config_data.STD6,
               sys_config_data.STD7, sys_config_data.REAL1, sys_config_data.REAL2,
               sys_config_data.REAL3, sys_config_data.REAL4, sys_config_data.REAL5,
               sys_config_data.REAL6, sys_config_data.REAL7, sys_config_data.X0,
               sys_config_data.Y0, sys_config_data.X1, sys_config_data.Y1,
               sys_config_data.location, sys_config_data.inspector,
               sys_config_data.project_no, sys_config_data.device_id);
}

void cJson_test(void)
{
    cfg_value_t v;

    v.type = CFG_TYPE_FLOAT;

    v.u.f = 10.0f;   cfg_write_item("Calibration/STD1", &v);
    v.u.f = 20.0f;   cfg_write_item("Calibration/STD2", &v);
    v.u.f = 30.0f;   cfg_write_item("Calibration/STD3", &v);
    v.u.f = 40.0f;   cfg_write_item("Calibration/STD4", &v);
    v.u.f = 50.0f;   cfg_write_item("Calibration/STD5", &v);
    v.u.f = 60.0f;   cfg_write_item("Calibration/STD6", &v);
    v.u.f = 70.0f;   cfg_write_item("Calibration/STD7", &v);
    v.u.f = 9.8f;    cfg_write_item("Calibration/REAL1", &v);
    v.u.f = 19.6f;   cfg_write_item("Calibration/REAL2", &v);
    v.u.f = 29.4f;   cfg_write_item("Calibration/REAL3", &v);
    v.u.f = 39.2f;   cfg_write_item("Calibration/REAL4", &v);
    v.u.f = 49.0f;   cfg_write_item("Calibration/REAL5", &v);
    v.u.f = 58.8f;   cfg_write_item("Calibration/REAL6", &v);
    v.u.f = 68.6f;   cfg_write_item("Calibration/REAL7", &v);
    v.u.f = 1.0f;    cfg_write_item("Calibration/X0", &v);
    v.u.f = 2.0f;    cfg_write_item("Calibration/Y0", &v);
    v.u.f = 3.0f;    cfg_write_item("Calibration/X1", &v);
    v.u.f = 4.0f;    cfg_write_item("Calibration/Y1", &v);

    v.type = CFG_TYPE_STRING;
    strncpy(v.u.s, "shanghai", sizeof(v.u.s));  cfg_write_item("Setting/location", &v);
    strncpy(v.u.s, "joe", sizeof(v.u.s));       cfg_write_item("Setting/inspector", &v);
    strncpy(v.u.s, "001", sizeof(v.u.s));       cfg_write_item("Setting/Project_No.", &v);
    strncpy(v.u.s, "DEV0001", sizeof(v.u.s));   cfg_write_item("Setting/Device_ID", &v);

    /* read back */
    cfg_value_t r;
    if (cfg_read_item("Calibration/STD1", &r) == FR_OK)
        rt_kprintf("STD1: %.2f\n", r.u.f);
    if (cfg_read_item("Setting/location", &r) == FR_OK)
        rt_kprintf("location: %s\n", r.u.s);
    if (cfg_read_item("Setting/inspector", &r) == FR_OK)
        rt_kprintf("inspector: %s\n", r.u.s);
    if (cfg_read_item("Setting/Project_No.", &r) == FR_OK)
        rt_kprintf("Project_No: %s\n", r.u.s);
    if (cfg_read_item("Setting/Device_ID", &r) == FR_OK)
        rt_kprintf("Device_ID: %s\n", r.u.s);
}
