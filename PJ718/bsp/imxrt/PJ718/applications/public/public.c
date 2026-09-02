#include "public.h"
#include <math.h>
#include <stdlib.h>
#include <stdio.h>
#include <stdarg.h>

#include <errno.h>
#include <limits.h>
#include <ctype.h>


/*冒泡排序--从大到小排序*/
void sort_float(float* src, uint16_t len)
{
    float tem = 0;
    uint8_t i = 0, j = 0;

    if(src == RT_NULL) return;

    float* p = src;

    for(i = 0; i < len; i++)
    {
        for(j = 0; j < len - i - 1; j++)
        {
            if(p[j] < p[j + 1])
            {
                tem = p[j];
                p[j] = p[j + 1];
                p[j + 1] = tem;
            }
        }
    }
}



// 函数定义
double calculateAverage(double arr[], int size) 
{
    double sum = 0.0;
    for (int i = 0; i < size; i++) 
	  {
        sum += arr[i]; // 累加数组元素
    }
    return sum / size; // 计算平均数
}



/*冒泡排序--从大到小排序*/
void Sort_Float(int* src, uint16_t len)
{
    int tem = 0;
    uint8_t i = 0, j = 0;

    if(src == RT_NULL) return;

    int* p = src;

    for(i = 0; i < len; i++)
    {
        for(j = 0; j < len - i - 1; j++)
        {
            if(p[j] < p[j + 1])
            {
                tem = p[j];
                p[j] = p[j + 1];
                p[j + 1] = tem;
            }
        }
    }
}


/************************************************************************************************
*   函 数 名: Get_decimal
*   功能说明: 获得数值小数部分
*   形    参：dt输入数据 deci小数位数,最多保留4位小数
*   返 回 值: 放大后的小数部分
*************************************************************************************************/
uint16_t Get_decimal(double dt,uint8_t deci)   //获得数值小数部分 dt为要打印的小数值，deci为要保留的小数
{
    long x1=0;
    uint32_t x2=0,x3=0;
    if(deci>4) deci=4;
    if(deci<1) deci=1;
    switch(deci)
    {
        case 1: x3=10; break;
        case 2: x3=10*10;break;
        case 3: x3=10*10*10;break;
        case 4: x3=10*10*10*10;break;
        default:break;
    }
    x1=(long)(dt*x3);  
    x2=(uint16_t)(x1%x3);
    return x2;
}


str_to_hex_t hexvalue[] = {{'0', 0}, {'1', 1}, {'2', 2}, {'3', 3}, {'4', 4}, {'5', 5}, {'6', 6}, {'7', 7}, {'8', 8}, {'9', 9}, {'A', 0xa}, {'B', 0xb}, {'C', 0xc}, {'D', 0xd}, {'E', 0xe}, {'F', 0xf}};
/*字符十六进制---数值十六进制转换表 ----比如："12FA"-->4858*/
str_to_hex_t table_of_hexvalue[] = {{'0', 0}, {'1', 1}, {'2', 2}, {'3', 3}, {'4', 4}, {'5', 5}, {'6', 6}, {'7', 7}, {'8', 8}, {'9', 9}, {'A', 10}, {'B', 11}, {'C', 12}, {'D', 13}, {'E', 14}, {'F', 15}};
str_to_hex_t table_of_Hexvalue[] = {{'0', 0}, {'1', 1}, {'2', 2}, {'3', 3}, {'4', 4}, {'5', 5}, {'6', 6}, {'7', 7}, {'8', 8}, {'9', 9}, {'a', 10}, {'b', 11}, {'c', 12}, {'d', 13}, {'e', 14}, {'f', 15}};
/*ASCII码表*/
str_to_hex_t table_of_ASCII[] =
{
    {'\n', 0x0A},
    {'\r', 0x0D},
    {' ', 0x20},
    {'!', 0x21},
    {'"', 0x22},
    {'#', 0x23},
    {'$', 0x24},
    {'%', 0x25},
    {'&', 0x26},
    {'(', 0x28},
    {')', 0x29},
    {'*', 0x2A},
    {'+', 0x2B},
    {',', 0x2C},
    {'-', 0x2D},
    {'.', 0x2E},
    {'/', 0x2F},
    {'0', 0x30},
    {'1', 0x31},
    {'2', 0x32},
    {'3', 0x33},
    {'4', 0x34},
    {'5', 0x35},
    {'6', 0x36},
    {'7', 0x37},
    {'8', 0x38},
    {'9', 0x39},
    {':', 0x3A},
    {';', 0x3B},
    {'<', 0x3C},
    {'=', 0x3D},
    {'>', 0x3E},
    {'?', 0x3F},
    {'@', 0x40},
    {'A', 0x41},
    {'B', 0x42},
    {'C', 0x43},
    {'D', 0x44},
    {'E', 0x45},
    {'F', 0x46},
    {'G', 0x47},
    {'H', 0x48},
    {'I', 0x49},
    {'J', 0x4A},
    {'K', 0x4B},
    {'L', 0x4C},
    {'M', 0x4D},
    {'N', 0x4E},
    {'O', 0x4F},
    {'P', 0x50},
    {'Q', 0x51},
    {'R', 0x52},
    {'S', 0x53},
    {'T', 0x54},
    {'U', 0x55},
    {'V', 0x56},
    {'W', 0x57},
    {'X', 0x58},
    {'Y', 0x59},
    {'Z', 0x5A},
    {'[', 0x5B},
    {'\\', 0x5C},
    {']', 0x5D},
    {'^', 0x5E},
    {'_', 0x5F},
    {'`', 0x60},
    {'a', 0x61},
    {'b', 0x62},
    {'c', 0x63},
    {'d', 0x64},
    {'e', 0x65},
    {'f', 0x66},
    {'g', 0x67},
    {'h', 0x68},
    {'i', 0x69},
    {'j', 0x6A},
    {'k', 0x6B},
    {'l', 0x6C},
    {'m', 0x6D},
    {'n', 0x6E},
    {'o', 0x6F},
    {'p', 0x70},
    {'q', 0x71},
    {'r', 0x72},
    {'s', 0x73},
    {'t', 0x74},
    {'u', 0x75},
    {'v', 0x76},
    {'w', 0x77},
    {'x', 0x78},
    {'y', 0x79},
    {'z', 0x7A},
    {'{', 0x7B},
    {'|', 0x7C},
    {'}', 0x7D},
    {'~', 0x7E},

};


/*字符十六进制转十进制输出*/
uint32_t strhex_to_dec(const char *str)
{
    uint32_t res = 0;
    uint8_t i = 0, j = 0;
    uint8_t hex[4] = {0};
    uint16_t dec[4] = {0};

    if(str == RT_NULL) return 0;
    const char* p = str;
    for(i = 0; i < 4; i++)
    {
        for(j = 0; j < 16; j++)
        {
            if(p[i] == table_of_hexvalue[j].ch)
            {
                hex[i] = table_of_hexvalue[j].hex_val;
                break;
            }
        }
    }

    dec[0] = hex[0] * 4096;
    dec[1] = hex[1] * 256;
    dec[2] = hex[2] * 16;
    dec[3] = hex[3] * 1;

    for(i = 0; i < 4; i++)
    {
        res += dec[i];
    }

    return res;
}

/*

*/
uint32_t strhex_to_Dec(const char *str)
{
    uint32_t res = 0;
    uint8_t i = 0, j = 0;
    uint8_t hex[4] = {0};
    uint16_t dec[4] = {0};
    if(str == RT_NULL) return 0;
    const char* p = str;
    for(i = 0; i < 4; i++)
    {
        for(j = 0; j < 16; j++)
        {
            if(p[i] == table_of_hexvalue[j].ch)
            {
                hex[i] = table_of_hexvalue[j].hex_val;
                break;
            }
        }
    }
		dec[0] = hex[0] * 4096;
		dec[1] = hex[1] * 256;
		dec[2] = hex[2] * 16;
		dec[3] = hex[3] * 1;
		
		for(i = 0; i < 4; i++)
		{
				res += dec[i];
		}
		if(res>65000)
		{
		   res = 0;
		}
		return res;
}



uint32_t strHex_to_Dec(const char *str)
{
    uint32_t res = 0;
    uint8_t i = 0, j = 0;
    uint8_t hex[4] = {0};
    uint16_t dec[4] = {0};
    if(str == RT_NULL) return 0;
    const char* p = str;
    if(strlen(str)==1)
		{
				for(j = 0; j < 16; j++)
        {
            if(p[0] == table_of_hexvalue[j].ch)
            {
                hex[1] = table_of_hexvalue[j].hex_val;
                break;
            }
        }
				hex[0] = 0;
		}
		if(strlen(str)==2)
		{
				for(i = 0; i < 2; i++)
				{
						for(j = 0; j < 16; j++)
						{
								if(p[i] == table_of_hexvalue[j].ch)
								{
										hex[i] = table_of_hexvalue[j].hex_val;
//									  rt_kprintf("hex[%d]:%d\n",i,hex[i]);
										break;
								}
						}
				}
		}
    dec[0] = hex[0] * 16;
    dec[1] = hex[1] * 1;
    for(i = 0; i < 2; i++)
    {
        res += dec[i];
    }
    return res;
}

/*字符的十六进制转对应的字符输出---比如"534D465346362020" ->> "SMFSF6  " */
void Device_type_strhex_to_str(const char *src, char *des,int size)
{
    uint8_t i, j;
    uint8_t len = rt_strlen(src);
    uint8_t hex_val[16];
    uint8_t hex[8];

    if(src == RT_NULL || des == RT_NULL) return;

    const char* p = src;

    for(i = 0; i < len; i++)
    {
        for(j = 0; j < 15; j++)
        {
            if(p[i] == table_of_hexvalue[j].ch)
            {
                hex_val[i] = table_of_hexvalue[j].hex_val;
                break;
            }
        }
    }

    for(i = 0; i < 8; i++)
    {
        hex[i] = hex_val[i * 2] << 4 | hex_val[i * 2 + 1];
        snprintf(des,size, "%c%c%c-%c%c%c", hex[0], hex[1], hex[2], hex[3], hex[4], hex[5]);
    }
}


/*传感器软件版本十六进制转换为字符*/
/**
 * 将传感器软件版本的十六进制字符串转换为字符版本
 * @param src 原始16进制字符串 (输入)
 * @param des 转换后的目标字符串 (输出)
 * @param size des的缓冲区大小
 */
void version_strhex_to_str(const char *src, char *des, int size)
{
    if (src == NULL || des == NULL || size <= 0) {
        return; // 输入无效，不执行任何操作
    }

    size_t len = strlen(src);
    if (len % 2 != 0 || len == 0) {
        // 如果长度不是偶数，或者为空字符串，则不处理
        snprintf(des, size, "ERR");
        return;
    }

    uint8_t hex_val[len]; // 存储每个字符对应的数值
    memset(hex_val, 0, sizeof(hex_val)); // 初始化为0

    // 转换字符串中的每个字符为十六进制数值
    for (size_t i = 0; i < len; i++) {
        int found = 0; // 标志是否找到匹配的十六进制字符
        for (size_t j = 0; j < sizeof(table_of_hexvalue) / sizeof(table_of_hexvalue[0]); j++) {
            if (src[i] == table_of_hexvalue[j].ch) {
                hex_val[i] = table_of_hexvalue[j].hex_val;
                found = 1;
                break;
            }
        }
        if (!found) {
            // 出现非法字符
            snprintf(des, size, "ERR");
            return;
        }
    }

    // 将十六进制值组合成字节
    size_t hex_len = len / 2;
    uint8_t hex[hex_len];
    memset(hex, 0, sizeof(hex));

    for (size_t i = 0; i < hex_len; i++) {
        hex[i] = (hex_val[i * 2] << 4) | hex_val[i * 2 + 1]; // 高4位和低4位拼接
    }

    // 格式化输出到目标字符串
    size_t output_len = hex_len < (size_t)(size - 1) ? hex_len : (size_t)(size - 1);
    for (size_t i = 0; i < output_len; i++) {
        des[i] = (char)hex[i];
    }
    des[output_len] = '\0'; // 确保目标字符串以 \0 结尾
}


/*传感器内部唯一ID*/
void unique_id_transfer(const char*src, char*des,int size)
{
    uint16_t i, j;
    char hex_val[16] = {0};
    uint32_t hex[8] = {0};

    if(src == RT_NULL || des == RT_NULL) return;

    const char* p = src;

    /*将16进制字符通过查表转换为十六进制数值*/
    for(i = 0; i < 16; i++)
    {
        for(j = 0; j < 16; j++)
        {
            if(p[i] == table_of_hexvalue[j].ch)
            {
                hex_val[i] = table_of_hexvalue[j].hex_val;
                break;
            }
        }
    }

    /*将单个十六进制数值拼接成一个两位数的十六进制数值*/
    for(i = 0; i < 4; i++)
    {
        hex[i] = ((hex_val[i * 2] << 4) | (hex_val[i * 2 + 1])) & 0xff;
    }

    hex[4] = (hex_val[8] << 16) | (hex_val[9] << 8) | (hex_val[10] << 4) | (hex_val[11]);
    snprintf(des,size, "%c%c%.2d%.02d%.3d", hex[0], hex[1], hex[2], hex[3], hex[4]);
}




char hex_table[] = {'0', '1', '2', '3', '4', '5', '6', '7', '8', '9', 'A', 'B', 'C', 'D', 'E', 'F'};

void dec_strhex(uint16_t val, char* buff)
{
    int i = 0;

    while(val)
    {
        buff[3 - i] = hex_table[val % 16];
        val = val / 16;
        i++;
    }
}



/*ascii字符转换为十六进制*/
void ascii_hex(const char* src, char* des, size_t des_size)
{
    uint8_t i = 0;
    uint8_t j = 0;
    if (src == RT_NULL || des == RT_NULL) return;
    const char* p = src;
    while (p[i] != '\0')
    {
        // Check if we exceed destination buffer size
        if (i >= des_size - 1) 
				{
            break; // Avoid overflow
        }
        for (j = 0; j < sizeof(table_of_ASCII) / sizeof(table_of_ASCII[0]); j++)
        {
            if (p[i] == table_of_ASCII[j].ch)
            {
                des[i] = table_of_ASCII[j].hex_val; // Store hex value
                break;
            }
        }
        // If no match was found, we can handle it here
        // e.g., set des[i] to 0 or some default value
        if (j == sizeof(table_of_ASCII) / sizeof(table_of_ASCII[0])) 
				{
            des[i] = 0; // Or any other default value
        }
        i++;
    }
    des[i] = '\0'; // Null-terminate the destination string
}


/*十六进制转换为ascii字符*/
void hex_ascii(char*src, char* des, uint8_t len)
{
    uint8_t i = 0;
    uint8_t j = 0;

    if(src == RT_NULL || des == RT_NULL)  return;

    const char* p = src;

    while(len--)
    {
        for(j = 0; j < sizeof(table_of_ASCII) / sizeof(table_of_ASCII[0]); j++)
        {
            if(p[i] == table_of_ASCII[j].hex_val)
            {
                des[i] = table_of_ASCII[j].ch;
                break;
            }
        }

        i++;
    }
}


//十进制转换为字符十六进制
void dec_strdec(uint16_t val, char* buff)
{
    buff[0] = hex_table[val / 10000];

    if(buff[0] == '0')
    {
        buff[0] = '0';
    }

    buff[1] = hex_table[val % 10000 / 1000];
    buff[2] = hex_table[val % 10000 % 1000 / 100];
    buff[3] = hex_table[val % 10000 % 1000 % 100 / 10];
    buff[4] = hex_table[val % 10];
}



uint8_t HEX[] =
{
    0x00, 0x01, 0x02, 0x03, 0x04, 0x05, 0x06, 0x07, 0x08, 0x09, 0x0a, 0x0b, 0x0c, 0x0d, 0x0e, 0x0f
};
//十进制转十六进制
uint8_t dec_hex(uint8_t n)
{
    int res = 0;

    if(n <= 255)
    {
        res = (HEX[n / 16] << 4) | HEX[n % 16];
    }

    return res;
}


//延时
void delay200(uint16_t ms)
{
    uint16_t i, j;

    while(ms--)
    {
        for(j = 0; j < 5; j++);

        for(i = 0; i < 5; i++);
    }
}

/*******1毫秒延时 @24MHz*******/
void Delay_ms(uint16_t ms)
{
    uint16_t i, j;

    while(ms--)
    {
        for(i = 0; i < 80; i++)
        {
            for(j = 0; j < 100; j++);
        }
    }
}



//1微妙延时函数@2MHz
void Delay1us(uint16_t us)
{
    uint16_t i = 0;

    for(i = 0; i < us; i++);
}

//1微妙延时函数@16MHz
void delay_2us(uint16_t nCount)   //16M 晶振时  延时 1个微妙
{
    nCount *= 8;

    while(--nCount);
}

void Delay_1US(uint16_t nCount)   //16M 晶振时  延时 1个微妙
{
    nCount *= 5;            //等同于 nCount=nCount*3  相当于把nCount变量扩大3倍

    while(--nCount);
}

void rt_hw_us_delay(rt_uint32_t us)
{
    rt_uint32_t ticks;
    rt_uint32_t told, tnow, tcnt = 0;
    rt_uint32_t reload = SysTick->LOAD;

    /* 获得延时经过的 tick 数 */
    ticks = us * reload / (1000000 / RT_TICK_PER_SECOND);
    /* 获得当前时间 */
    told = SysTick->VAL;
    while (1)
    {
        /* 循环获得当前时间，直到达到指定的时间后退出循环 */
        tnow = SysTick->VAL;
        if (tnow != told)
        {
            if (tnow < told)
            {
                tcnt += told - tnow;
            }
            else
            {
                tcnt += reload - tnow + told;
            }
            told = tnow;
            if (tcnt >= ticks)
            {
                break;
            }
        }
    }
}


/*冒泡排序--从大到小排序*/
void sort(uint32_t* src, uint16_t len)
{
    uint32_t tem = 0;
    uint8_t i = 0, j = 0;

    if(src == RT_NULL) return;

    uint32_t* p = src;

    for(i = 0; i < len; i++)
    {
        for(j = 0; j < len - i - 1; j++)
        {
            if(p[j] < p[j + 1])
            {
                tem = p[j];
                p[j] = p[j + 1];
                p[j + 1] = tem;
            }
        }
    }
}




//十进制转16进制
uint32_t decimal_to_hexadecimal(uint32_t x)
{
    int i = 0;
    uint32_t hexadecimal_number = 0;
    uint8_t res[5] ;
    rt_memset(res, 0, 5);

    while(x > 0)
    {
        res[i] = HEX[x % 16];
        x /= 16;
        i++;
    }

    hexadecimal_number = res[4] << 16 | res [3] << 12 | res [2] << 8 | res[1] << 4 | res[0];
    return hexadecimal_number;
}


//十六进制转十进制
uint32_t hexadecimal_to_decimal(uint32_t x)
{
    uint32_t hexadecimal_number = 0, remainder = 0, count = 0;

    for(count = 0; x > 0; ++count)
    {
        remainder = x % 10;
        hexadecimal_number +=  remainder * pow(16, count);
        x = x / 10;
    }

    return hexadecimal_number;
}


//将ASCII码形式的十进制数转换为十六进制
uint32_t dec_ascii_to_hex(const uint8_t* data)
{
    uint32_t hex_res = 0;
		uint16_t val;
    if(data == RT_NULL) return 0;
    
    //将ascii十进制数转换为整数
    safe_atoi((char*)data ,NULL,&val); 
    //将整数转换为HEX
    hex_res = decimal_to_hexadecimal(val);
    return hex_res;
}

//将整数转换为ASCII字符
char* itoa(int num, char* str, int radix)
{
    /*索引表*/
    char index[] = "0123456789ABCDEF";
    unsigned unum;/*中间变量*/
    int i = 0, j, k;

    if(str == RT_NULL) return RT_NULL;

    /*确定unum的值*/
    if(radix == 10 && num < 0) /*十进制负数*/
    {
        unum = (unsigned) - num;
        str[i++] = '-';
    }
    else unum = (unsigned)num; /*其他情况*/

    /*转换*/
    do
    {
        str[i++] = index[unum % (unsigned)radix];
        unum /= radix;
    }
    while(unum);

    str[i] = '\0';

    /*逆序*/
    if(str[0] == '-')
        k = 1; /*十进制负数*/
    else
        k = 0;

    for(j = k; j <= (i - 1) / 2; j++)
    {
        char temp;
        temp = str[j];
        str[j] = str[i - 1 + k - j];
        str[i - 1 + k - j] = temp;
    }

    return str;
}




void get_ascii_reading_data_based_on_sensor_fraction(struct IR_tag * ir_obj,char* buff)
{
		//根据传感器系数决定显示多少位小数
		if(ir_obj->obtained_val.fraction_unit == 1)
		{
				snprintf((char*)buff, sizeof(buff), "%.0f  ", ir_obj->obtained_val.compensated_gas_concentration);
		}
		else if(ir_obj->obtained_val.fraction_unit == 0.1f)
		{
				snprintf((char*)buff, sizeof(buff), "%.1f  ", ir_obj->obtained_val.compensated_gas_concentration);
		}
		else if(ir_obj->obtained_val.fraction_unit == 0.01f)
		{
				snprintf((char*)buff, sizeof(buff), "%.2f  ", ir_obj->obtained_val.compensated_gas_concentration);
		}
		else if(ir_obj->obtained_val.fraction_unit == 0.001f)
		{
				snprintf((char*)buff, sizeof(buff),"%.3f  ", ir_obj->obtained_val.compensated_gas_concentration);
		}
}


void get_ascii_reading_data_based_on_sensor_fraction2(struct IR_tag * ir_obj,char* compensated,char* original)
{
		//根据传感器系数决定显示多少位小数
		if(ir_obj->obtained_val.fraction_unit == 1)
		{
				snprintf((char*)compensated,sizeof(compensated),  "%.0f  ", ir_obj->obtained_val.compensated_gas_concentration);
			  snprintf((char*)original,sizeof(original), "%.0f  ", ir_obj->obtained_val.gas_concentration_float);
		}
		else if(ir_obj->obtained_val.fraction_unit == 0.1f)
		{
				snprintf((char*)compensated,sizeof(compensated),  "%.1f  ", ir_obj->obtained_val.compensated_gas_concentration);
			  snprintf((char*)original, sizeof(original),"%.1f  ", ir_obj->obtained_val.gas_concentration_float);
		}
		else if(ir_obj->obtained_val.fraction_unit == 0.01f)
		{
				snprintf((char*)compensated,sizeof(compensated),  "%.2f  ", ir_obj->obtained_val.compensated_gas_concentration);
			  snprintf((char*)original,sizeof(original), "%.2f  ", ir_obj->obtained_val.gas_concentration_float);
		}
		else if(ir_obj->obtained_val.fraction_unit == 0.001f)
		{
				snprintf((char*)compensated,sizeof(compensated),  "%.3f  ", ir_obj->obtained_val.compensated_gas_concentration);
			  snprintf((char*)original,sizeof(original), "%.3f  ", ir_obj->obtained_val.gas_concentration_float);
		}
}



//判断指定时间是否到达 
rt_bool_t get_standby_sec(uint16_t stanby_time,uint8_t val)
{
	  rt_bool_t res = RT_FALSE;
	  static uint16_t temp = 0;
	  static uint16_t cnt = 0;
	  if(stanby_time!=0)
		{
				if(temp != val)
				{
						cnt++;
						temp = val;
				}
				if(cnt==stanby_time)
				{
						cnt = 0;
					  temp = 0;
						res = RT_TRUE;
				}
		}

		return res;
}



double safe_strtod(const char *input, double default_value) 
{
    char *endptr = NULL;
    double value = strtod(input, &endptr);

    // 检查转换是否成功
    if (*endptr != '\0') 
		{
        //rt_kprintf("*Invalid input: %s\n", input);
        return default_value; // 返回默认值
    }

    return value; // 返回成功解析的值
}


#define SAFE_ATOI_SUCCESS      0   // 转换成功
#define SAFE_ATOI_ERR_NULL    -1   // 输入为空
#define SAFE_ATOI_ERR_INVALID -2   // 无效字符
#define SAFE_ATOI_ERR_OVERFLOW -3  // 溢出

int safe_atoi(const char *str, uint8_t *result, uint16_t *res) 
{
    char *endptr;
    long val;

    // 检查输入参数是否为 NULL
    if (str == NULL || (result == NULL && res == NULL)) {
        return SAFE_ATOI_ERR_NULL;
    }

    // 跳过前导空白符（如空格、换行等）
    while (isspace((unsigned char)*str)) {
        str++;
    }

    // 检查字符串是否为空（即全是空白字符）
    if (*str == '\0') {
        return SAFE_ATOI_ERR_INVALID;
    }

    // 使用 strtol 将字符串转换为长整型
    errno = 0;  // 清除 errno
    val = strtol(str, &endptr, 10);

    // 检测是否发生溢出或下溢
    if ((errno == ERANGE && (val == LONG_MAX || val == LONG_MIN)) || val > UINT16_MAX || val < 0) 
		{
        return SAFE_ATOI_ERR_OVERFLOW;
    }

    // 检测是否有无效字符
    if (endptr == str || *endptr != '\0') 
	  {
        return SAFE_ATOI_ERR_INVALID;
    }

    // 转换成功，更新结果
    if (result != NULL && val <= UINT8_MAX)
   	{
        *result = (uint8_t)val;
    } 
	  else if (result != NULL) 
	  {
         return SAFE_ATOI_ERR_OVERFLOW;  // 如果值超出 uint8_t 范围
    }

    if (res != NULL) 
	  {
        *res = (uint16_t)val;
    }

    return SAFE_ATOI_SUCCESS;
}


