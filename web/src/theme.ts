import type { ThemeConfig } from 'ant-design-vue/es/config-provider/context';

/**
 * 方案二：温润纸感编辑室（Warm Atelier）Ant Design Vue 定制主题令牌。
 * 对应随机数种子 #665330 的色彩与圆角规范。
 */
export const warmAtelierTheme: ThemeConfig = {
  token: {
    colorPrimary: '#B8522E',
    colorInfo: '#B8522E',
    colorSuccess: '#2F6F5E',
    colorWarning: '#C67D24',
    colorError: '#B91C1C',
    colorTextBase: '#26211B',
    colorBgBase: '#FAF8F4',
    colorBgLayout: '#F8F5F0',
    colorBgContainer: '#FFFFFF',
    colorBorder: '#E5DDD0',
    colorBorderSecondary: '#EFE9DE',
    borderRadius: 10,
    fontFamily: '"PingFang SC", "Microsoft YaHei", "Segoe UI", sans-serif',
    fontSize: 13.5
  },
  components: {
    Button: {
      borderRadius: 8,
      controlHeight: 34
    },
    Table: {
      colorFillAlter: '#FAF8F4',
      colorTextHeading: '#635A4E',
      colorBorderSecondary: '#F0EAE0'
    },
    Modal: {
      colorBgElevated: '#FFFFFF'
    }
  }
};
