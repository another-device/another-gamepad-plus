(function () {
  'use strict';

  var root = document.documentElement;
  var themeToggle = document.getElementById('theme-toggle');
  var themeColor = document.querySelector('meta[name="theme-color"]');
  var systemTheme = window.matchMedia('(prefers-color-scheme: light)');
  var REPO = 'another-device/another-gamepad-plus';

  function storedTheme() {
    try {
      return localStorage.getItem('agp-theme');
    } catch (e) {
      return null;
    }
  }

  function applyTheme(theme) {
    root.setAttribute('data-theme', theme);
    if (themeColor) {
      themeColor.setAttribute('content', theme === 'light' ? '#f6f7fb' : '#07090f');
    }
    if (themeToggle) {
      themeToggle.setAttribute('aria-label', theme === 'light' ? '切换到深色主题' : '切换到浅色主题');
    }
  }

  applyTheme(root.getAttribute('data-theme') === 'light' ? 'light' : 'dark');

  if (themeToggle) {
    themeToggle.addEventListener('click', function () {
      var next = root.getAttribute('data-theme') === 'light' ? 'dark' : 'light';
      applyTheme(next);
      try {
        localStorage.setItem('agp-theme', next);
      } catch (e) {
        /* 无痕模式下忽略存储失败 */
      }
    });
  }

  if (systemTheme.addEventListener) {
    systemTheme.addEventListener('change', function (event) {
      if (!storedTheme()) {
        applyTheme(event.matches ? 'light' : 'dark');
      }
    });
  }

  // 滚动后让导航栏浮出
  var nav = document.getElementById('nav');
  function updateNav() {
    if (nav) {
      nav.classList.toggle('is-scrolled', window.scrollY > 8);
    }
  }
  updateNav();
  window.addEventListener('scroll', updateNav, { passive: true });

  // 进入视口时淡入
  var revealItems = document.querySelectorAll('[data-reveal]');
  var reduceMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;

  if (reduceMotion || !('IntersectionObserver' in window)) {
    revealItems.forEach(function (item) {
      item.classList.add('is-visible');
    });
  } else {
    document.querySelectorAll('.feature-grid .feature').forEach(function (item, index) {
      item.style.transitionDelay = ((index % 3) * 70) + 'ms';
    });

    var observer = new IntersectionObserver(function (entries) {
      entries.forEach(function (entry) {
        if (entry.isIntersecting) {
          entry.target.classList.add('is-visible');
          observer.unobserve(entry.target);
        }
      });
    }, { threshold: 0.12, rootMargin: '0px 0px -40px' });

    revealItems.forEach(function (item) {
      observer.observe(item);
    });
  }

  // 复制 Lua 示例
  var copyButton = document.getElementById('copy-code');
  var luaCode = document.getElementById('lua-code');

  if (copyButton && luaCode) {
    copyButton.addEventListener('click', function () {
      var text = luaCode.innerText;
      var done = function (message) {
        copyButton.textContent = message;
        window.setTimeout(function () {
          copyButton.textContent = '复制';
        }, 1800);
      };

      if (navigator.clipboard && navigator.clipboard.writeText) {
        navigator.clipboard.writeText(text).then(function () {
          done('已复制');
        }).catch(function () {
          done('复制失败');
        });
      } else {
        done('复制失败');
      }
    });
  }

  // 从 GitHub 读取最新版本号和安装包地址
  function applyRelease(release) {
    if (!release || !release.tag_name) {
      return;
    }

    var tag = release.tag_name;
    var version = tag.charAt(0) === 'v' ? tag : 'v' + tag;

    document.querySelectorAll('[data-latest-version]').forEach(function (node) {
      node.textContent = version;
    });

    var assets = release.assets || [];
    var asset = assets.find(function (item) {
      return /setup.*\.exe$/i.test(item.name);
    }) || assets.find(function (item) {
      return /\.exe$/i.test(item.name);
    });

    if (asset && asset.browser_download_url) {
      document.querySelectorAll('[data-download]').forEach(function (link) {
        link.href = asset.browser_download_url;
      });
    }
  }

  (function loadLatestRelease() {
    var cacheKey = 'agp-latest-release';
    try {
      var cached = sessionStorage.getItem(cacheKey);
      if (cached) {
        applyRelease(JSON.parse(cached));
        return;
      }
    } catch (e) {
      /* 缓存不可用时继续请求 */
    }

    if (!window.fetch) {
      return;
    }

    fetch('https://api.github.com/repos/' + REPO + '/releases/latest', {
      headers: { Accept: 'application/vnd.github+json' }
    }).then(function (response) {
      return response.ok ? response.json() : null;
    }).then(function (release) {
      if (!release) {
        return;
      }
      applyRelease(release);
      try {
        sessionStorage.setItem(cacheKey, JSON.stringify({
          tag_name: release.tag_name,
          assets: (release.assets || []).map(function (item) {
            return { name: item.name, browser_download_url: item.browser_download_url };
          })
        }));
      } catch (e) {
        /* 缓存写入失败不影响页面 */
      }
    }).catch(function () {
      /* 请求失败时保留下载页兜底链接 */
    });
  })();

  var year = document.getElementById('year');
  if (year) {
    year.textContent = String(new Date().getFullYear());
  }
})();
