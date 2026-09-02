/*
 * Copyright 2019-2021, 2023 NXP
 * All rights reserved.
 *
 * SPDX-License-Identifier: BSD-3-Clause
 */
#include "spi-lcd.h"
#include "lvgl_support.h"
#include "lvgl.h"
#if defined(SDK_OS_FREE_RTOS)
#include <rthw.h>
#include <rtthread.h>
#endif
#include "drv_touch.h"
#include "board.h"
#include "fsl_video_common.h"
#include "fsl_elcdif.h"
#include "fsl_lpi2c.h"
#include "fsl_gpio.h"
#include "fsl_cache.h"
#include "parameter.h" 
#include "parameter.h"
/*******************************************************************************
 * Definitions
 ******************************************************************************/
#define LCD_HSW 8
#define LCD_HFP 20
#define LCD_HBP 56

#define LCD_VSW 10
#define LCD_VFP 40
#define LCD_VBP 60

#define LVGL_CONFIG_FLUSH_DIRECT_MODE_ENABLE 0

#define LCD_POL_FLAGS \
    (kELCDIF_DataEnableActiveHigh | kELCDIF_VsyncActiveLow | kELCDIF_HsyncActiveLow | kELCDIF_DriveDataOnFallingClkEdge )

#if (LV_COLOR_DEPTH == 16)
#define LCD_FB_BYTE_PER_PIXEL 2
#define LCDIF_PIXEL_FORMAT    kELCDIF_PixelFormatRGB565
#define LCD_LCDIF_DATA_BUS    kELCDIF_DataBus16Bit
#elif ((LV_COLOR_DEPTH == 8) || (LV_COLOR_DEPTH == 1))
#define LCD_FB_BYTE_PER_PIXEL 1
#define LCDIF_PIXEL_FORMAT    kELCDIF_PixelFormatRAW8
#define LCD_LCDIF_DATA_BUS    kELCDIF_DataBus8Bit
#elif (LV_COLOR_DEPTH == 32)
#define LCD_FB_BYTE_PER_PIXEL 4
#define LCDIF_PIXEL_FORMAT    kELCDIF_PixelFormatXRGB8888
#define LCD_LCDIF_DATA_BUS    kELCDIF_DataBus16Bit
#else
#error Color Depth not supported
#endif

/* Cache line size. */
#ifndef FSL_FEATURE_L2CACHE_LINESIZE_BYTE
#define FSL_FEATURE_L2CACHE_LINESIZE_BYTE 0
#endif
#ifndef FSL_FEATURE_L1DCACHE_LINESIZE_BYTE
#define FSL_FEATURE_L1DCACHE_LINESIZE_BYTE 0
#endif

#if (FSL_FEATURE_L2CACHE_LINESIZE_BYTE > FSL_FEATURE_L1DCACHE_LINESIZE_BYTE)
#define DEMO_CACHE_LINE_SIZE FSL_FEATURE_L2CACHE_LINESIZE_BYTE
#else
#define DEMO_CACHE_LINE_SIZE FSL_FEATURE_L1DCACHE_LINESIZE_BYTE
#endif

#if (DEMO_CACHE_LINE_SIZE > FRAME_BUFFER_ALIGN)
#define DEMO_FB_ALIGN DEMO_CACHE_LINE_SIZE
#else
#define DEMO_FB_ALIGN FRAME_BUFFER_ALIGN
#endif

#if (LV_ATTRIBUTE_MEM_ALIGN_SIZE > DEMO_FB_ALIGN)
#undef DEMO_FB_ALIGN
#define DEMO_FB_ALIGN LV_ATTRIBUTE_MEM_ALIGN_SIZE
#endif

#define DEMO_FB_SIZE \
    (((LCD_WIDTH * LCD_HEIGHT * LCD_FB_BYTE_PER_PIXEL) + DEMO_FB_ALIGN - 1) & ~(DEMO_FB_ALIGN - 1))

/*******************************************************************************
 * Prototypes
 ******************************************************************************/
 void DEMO_InitLcd(void);
static void DEMO_InitLcdClock(void);
 
static void DEMO_FlushDisplay(lv_disp_drv_t *disp_drv, const lv_area_t *area, lv_color_t *color_p);
#if LV_USE_GPU_NXP_PXP
static void DEMO_CleanInvalidateCache(lv_disp_drv_t *disp_drv);
#endif

#if ((LV_COLOR_DEPTH == 8) || (LV_COLOR_DEPTH == 1))
/*
 * To support 8 color depth and 1 color depth with this board, color palette is
 * used to map 256 color to 2^16 color.
 */
static void DEMO_SetLcdColorPalette(void);
#endif

/*******************************************************************************
 * Variables
 ******************************************************************************/
static volatile bool s_framePending;
#if defined(SDK_OS_FREE_RTOS)
static rt_sem_t s_frameSema;
#endif
SDK_ALIGN(static uint32_t s_frameBuffer0[DEMO_FB_SIZE], DEMO_FB_ALIGN);

SDK_ALIGN(static uint32_t s_frameBuffer1[DEMO_FB_SIZE], DEMO_FB_ALIGN);
static struct rt_event_touch emouse;
static struct rt_messagequeue t_mq;
static struct rt_event_touch msg_pool[5]; 
static volatile rt_bool_t s_curFrameBuffer = 1;


static void DEMO_InitLcdClock(void)
{
	
	  /* DeInit Video PLL. */
    CLOCK_DeinitVideoPll();
	
    /*
     * The desired output frame rate is 60Hz. So the pixel clock frequency is:
     * (480 + 8 + 20 + 56) * (480 + 10 + 40 + 60) * 60 = 20M.
     * Here set the LCDIF pixel clock to 20M.
     */

    /*
     * Initialize the Video PLL.
     * Video PLL output clock is OSC24M * (loopDivider + (denominator / numerator)) / postDivider .
     */
    clock_video_pll_config_t config = 
	  {
        .loopDivider = 31,//54
        .postDivider = 8,//16
        .numerator   = 0,
        .denominator = 0,
    };
    
    CLOCK_InitVideoPll(&config);

    /*
     * 000 derive clock from PLL2
     * 001 derive clock from PLL3 PFD3
     * 010 derive clock from PLL5
     * 011 derive clock from PLL2 PFD0
     * 100 derive clock from PLL2 PFD1
     * 101 derive clock from PLL3 PFD1
     */
    CLOCK_SetMux(kCLOCK_LcdifPreMux, 2);
    CLOCK_SetDiv(kCLOCK_LcdifPreDiv,1);
    CLOCK_SetDiv(kCLOCK_LcdifDiv, 1);

}



#if ((LV_COLOR_DEPTH == 8) || (LV_COLOR_DEPTH == 1))
static void DEMO_SetLcdColorPalette(void)
{
    /*
     * To support 8 color depth and 1 color depth with this board, color palette is
     * used to map 256 color to 2^16 color.
     *
     * LVGL 1-bit color depth still uses 8-bit per pixel, so the palette size is the
     * same with 8-bit color depth.
     *
     * Use ELCDIF_UpdateLut to set color palette, for better performance,
     * an color palette array(LUT) can be defined and filled first, then call
     * ELCDIF_UpdateLut to set one time. Here use another way, call ELCDIF_UpdateLut
     * many times, and update only one item each time, then the array is not necessary,
     * for smaller stack usage.
     */
    uint32_t palette;

#if (LV_COLOR_DEPTH == 8)
    lv_color_t color;
    color.full = 0U;

    /* RGB332 map to RGB565 */
    for (int i = 0; i < 256U; i++)
    {
        palette = ((uint32_t)color.ch.blue << 3U) | ((uint32_t)color.ch.green << 8U) | ((uint32_t)color.ch.red << 13U);
        color.full++;
        ELCDIF_UpdateLut(LCDIF, kELCDIF_Lut0, i, &palette, 1);
    }
#elif (LV_COLOR_DEPTH == 1)
    for (int i = 0; i < 256U;)
    {
        /*
         * Pixel map:
         * 0bXXXXXXX1 -> 0xFFFF
         * 0bXXXXXXX0 -> 0x0000
         */
        palette = 0x0000U;
        ELCDIF_UpdateLut(LCDIF, kELCDIF_Lut0, i, &palette, 1);
        i++;
        palette = 0xFFFFU;
        ELCDIF_UpdateLut(LCDIF, kELCDIF_Lut0, i, &palette, 1);
        i++;
    }
#endif

    ELCDIF_EnableLut(LCDIF, true);
}
#endif



void DEMO_InitLcd(void)
{    
     NVIC_DisableIRQ(LCDIF_IRQn);
	   
	  
     /* Initialize the display. */
     elcdif_rgb_mode_config_t config = 
		 {
					.panelWidth    = LCD_WIDTH,
					.panelHeight   = LCD_HEIGHT,
					.hsw           = LCD_HSW,
					.hfp           = LCD_HFP,
					.hbp           = LCD_HBP,
					.vsw           = LCD_VSW,
					.vfp           = LCD_VFP,
					.vbp           = LCD_VBP,
					.polarityFlags = LCD_POL_FLAGS,
					/* lvgl starts render in frame buffer 0, so show frame buffer 1 first. */
					.bufferAddr  = (uint32_t)s_frameBuffer0,
					.pixelFormat = LCDIF_PIXEL_FORMAT,
					.dataBus     = LCD_LCDIF_DATA_BUS,
			};

    /* Clear frame buffer. */
    rt_memset((void *)s_frameBuffer0, 0, sizeof(s_frameBuffer0));
    
    #if defined(SDK_OS_FREE_RTOS)
    s_frameSema = rt_sem_create("s_framsema",0,RT_IPC_FLAG_FIFO);
    if (NULL == s_frameSema)
    {
        rt_kprintf("Frame semaphore create failed\r\n");
        RT_ASSERT(0);
    }
		
		/* No frame pending. */
    s_framePending = false;
    #endif 
		
#if defined(SDK_OS_FREE_RTOS)
    NVIC_SetPriority(LCDIF_IRQn,3);
#endif
   
		DEMO_InitLcdClock();
    ELCDIF_RgbModeInit(LCDIF, &config);
#if ((LV_COLOR_DEPTH == 8) || (LV_COLOR_DEPTH == 1))
    DEMO_SetLcdColorPalette();
#endif
		
    ELCDIF_EnableInterrupts(LCDIF, kELCDIF_CurFrameDoneInterruptEnable);
    NVIC_EnableIRQ(LCDIF_IRQn);	
    ELCDIF_RgbModeStart(LCDIF);
			
		
}

#if LV_USE_GPU_NXP_PXP
static void DEMO_CleanInvalidateCache(lv_disp_drv_t *disp_drv)
{
    SCB_CleanInvalidateDCache();
}
#endif

void LCDIF_IRQHandler(void)
{
    uint32_t intStatus = ELCDIF_GetInterruptStatus(LCDIF);
    ELCDIF_ClearInterruptStatus(LCDIF, intStatus);
    if (s_framePending)
    {
        if (intStatus & kELCDIF_CurFrameDone)
        {
            s_framePending = false;
					  rt_sem_release(s_frameSema);
        }
    }
}



AT_QUICKACCESS_SECTION_DATA(static void DEMO_UpdateDualBuffer(lv_disp_drv_t* disp_drv, const lv_area_t* area, lv_color_t* colour_p))
{
    lv_disp_t* disp = _lv_refr_get_disp_refreshing();
    lv_coord_t hres = lv_disp_get_hor_res(disp);
    uint16_t a;
    lv_color_t* buf_cpy;

    // 确定目标缓冲区
    buf_cpy = (colour_p == disp_drv->draw_buf->buf1) ? disp_drv->draw_buf->buf2 : disp_drv->draw_buf->buf1;

    // 预先计算 ver_res
    lv_coord_t ver_res = disp_drv->ver_res;

    for (a = 0; a < disp->inv_p; a++) 
    {
        if (disp->inv_area_joined[a]) continue;  // 只复制不属于另一个区域的区域

        lv_area_t* area = &disp->inv_areas[a]; // 减少访问
        lv_coord_t w = lv_area_get_width(area);
        lv_coord_t y_start = area->y1;
        lv_coord_t y_end = area->y2;

        // 确保 y 只在有效范围内
        if (y_start >= ver_res) continue; // 避免不必要的循环
        if (y_end >= ver_res) y_end = ver_res - 1;

        for (lv_coord_t y = y_start; y <= y_end; y++) 
        {
            rt_memcpy(buf_cpy + (y * hres + area->x1), colour_p + (y * hres + area->x1), w * sizeof(lv_color_t));
        }
    }
}





AT_QUICKACCESS_SECTION_DATA(static void lv_flush_display_direct(lv_disp_drv_t *disp_drv, const lv_area_t *area, lv_color_t *color_p))
{
    /** Before new frame flushing, clear previous frame flush done status. s_framePending = true;*/
	  rt_sem_take(s_frameSema, RT_WAITING_FOREVER);
    if (lv_disp_flush_is_last(disp_drv)) 
		{
        DCACHE_CleanInvalidateByRange((uint32_t)color_p, DEMO_FB_SIZE);
			  DEMO_UpdateDualBuffer(disp_drv, area, color_p);
			  ELCDIF_SetNextBufferAddr(LCDIF, (uint32_t)color_p);
			  lv_disp_flush_ready(disp_drv);
    }
    else
		{
		    lv_disp_flush_ready(disp_drv);
		}
}




static void DEMO_FlushDisplay(lv_disp_drv_t *disp_drv, const lv_area_t *area, lv_color_t *color_p)
{
	  DCACHE_CleanInvalidateByRange((uint32_t)color_p, DEMO_FB_SIZE);

    ELCDIF_SetNextBufferAddr(LCDIF, (uint32_t)color_p);
    s_framePending = true;

    if (rt_sem_take(s_frameSema, RT_WAITING_FOREVER) == RT_EOK)
    {
        /* IMPORTANT!!!
         * Inform the graphics library that you are ready with the flushing*/
        lv_disp_flush_ready(disp_drv);
			  //rt_kprintf("Display flush  \r\n");
    }
    else
    {
        rt_kprintf("Display flush failed\r\n");
        assert(0);
    }

}




#include "drv_touch.h"
extern int rt_touch_init(void);
/*Initialize your touchpad*/
static void DEMO_InitTouch(void)
{
     rt_touch_init();
}


#include "io_control.h" 
status_t GT911_GetSingleTouch(void *handle, int *touch_x, int *touch_y)
{
    status_t status;
	  static rt_bool_t flag = RT_FALSE;
	  if(flag==RT_FALSE)
		{
				rt_touch_mq_init(&t_mq,msg_pool,sizeof(msg_pool));	
			  flag = RT_TRUE;
		}
    if (rt_mq_recv(&t_mq, &emouse, sizeof(struct rt_event_touch),5) == RT_EOK)
    {
				*touch_x = emouse.x;
				*touch_y = emouse.y;
				status =  kStatus_Success;
			 
    }
    else
    {
        status = (status_t)kStatus_TOUCHPANEL_NotTouched;
    }
    return status;
} 


extern status_t GT911_GetSingleTouch(void *handle, int *touch_x, int *touch_y);
/* Will be called by the library to read the touchpad */
static void DEMO_ReadTouch(lv_indev_drv_t *drv, lv_indev_data_t *data)
{
    static int touch_x = 0;
    static int touch_y = 0;
	  if(get_lcd_touch_lock()==RT_FALSE)
		{
				if (kStatus_Success == GT911_GetSingleTouch(NULL, &touch_x, &touch_y))
				{
						data->state = LV_INDEV_STATE_PR;
						set_touch_sta(RT_TRUE);
						set_touch_status(RT_TRUE);
						//rt_kprintf("LV_INDEV_STATE_PR\n");
				}
				else
				{
						data->state = LV_INDEV_STATE_REL;
					  
						//rt_kprintf("LV_INDEV_STATE_REL\n");
				}
				/*Set the last pressed coordinates*/
				data->point.x = touch_x  ;
				data->point.y = touch_y  ;
		}
}

/*******************************************************************************
 * Code
 ******************************************************************************/
void lv_port_disp_init(void)
{
    static lv_disp_draw_buf_t disp_buf;
    static lv_disp_drv_t disp_drv;       /*Descriptor of a display driver*/
	  lv_disp_draw_buf_init(&disp_buf, s_frameBuffer0, s_frameBuffer1,DEMO_FB_SIZE );
	  /*-------------------------
     * Initialize your display
     * -----------------------*/
    DEMO_InitLcd();

    /*-----------------------------------
     * Register the display in LVGL
     *----------------------------------*/
    lv_disp_drv_init(&disp_drv); /*Basic initialization*/
    /*Set up the functions to access to your display*/
    /*Set the resolution of the display*/
    disp_drv.hor_res = LCD_WIDTH;
    disp_drv.ver_res = LCD_HEIGHT;

#if 0
	  disp_drv.direct_mode = 1;
    disp_drv.flush_cb = lv_flush_display_direct;
#else
    /*Used to copy the buffer's content to the display*/
    disp_drv.flush_cb = DEMO_FlushDisplay;
    disp_drv.full_refresh = 1;
#endif

#if LV_USE_GPU_NXP_PXP
    disp_drv.clean_dcache_cb = DEMO_CleanInvalidateCache;
#endif
    /*Set a display buffer*/
    disp_drv.draw_buf = &disp_buf;

    /*Finally register the driver*/
    lv_disp_drv_register(&disp_drv);
		
		
}





void lv_port_indev_init(void)
{
    static lv_indev_drv_t indev_drv;
    /*------------------
     * Touchpad
     * -----------------*/
    /*Initialize your touchpad */
    DEMO_InitTouch();
    /*Register a touchpad input device*/
    lv_indev_drv_init(&indev_drv);
    indev_drv.type  = LV_INDEV_TYPE_POINTER;
    indev_drv.read_cb = DEMO_ReadTouch;
    lv_indev_drv_register(&indev_drv);
	  set_lcd_touch_lock(RT_FALSE);
	  
}
