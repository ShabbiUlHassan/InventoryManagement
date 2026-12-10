/* ========================================
   Inventory Management - Site JavaScript
   ======================================== */

(function() {
  'use strict';

  // ========================================
  // Sidebar Toggle (Mobile)
  // ========================================
  function initSidebar() {
    const sidebar = document.getElementById('sidebar');
    const sidebarOverlay = document.getElementById('sidebarOverlay');
    const sidebarToggle = document.getElementById('sidebarToggle');
    const mobileSidebarToggle = document.getElementById('mobileSidebarToggle');

    function openSidebar() {
      sidebar.classList.add('active');
      sidebarOverlay.classList.add('active');
      document.body.style.overflow = 'hidden';
      if (sidebarToggle) sidebarToggle.setAttribute('aria-expanded', 'true');
      if (mobileSidebarToggle) mobileSidebarToggle.setAttribute('aria-expanded', 'true');
    }

    function closeSidebar() {
      sidebar.classList.remove('active');
      sidebarOverlay.classList.remove('active');
      document.body.style.overflow = '';
      if (sidebarToggle) sidebarToggle.setAttribute('aria-expanded', 'false');
      if (mobileSidebarToggle) mobileSidebarToggle.setAttribute('aria-expanded', 'false');
    }

    function toggleSidebar() {
      if (sidebar.classList.contains('active')) {
        closeSidebar();
      } else {
        openSidebar();
      }
    }

    if (sidebarToggle) {
      sidebarToggle.addEventListener('click', toggleSidebar);
    }

    if (mobileSidebarToggle) {
      mobileSidebarToggle.addEventListener('click', toggleSidebar);
    }

    if (sidebarOverlay) {
      sidebarOverlay.addEventListener('click', closeSidebar);
    }

    // Close sidebar on escape key
    document.addEventListener('keydown', function(e) {
      if (e.key === 'Escape' && sidebar.classList.contains('active')) {
        closeSidebar();
      }
    });

    // Close sidebar when clicking a nav link on mobile
    const navLinks = sidebar?.querySelectorAll('.nav-link');
    navLinks?.forEach(link => {
      link.addEventListener('click', function() {
        if (window.innerWidth < 992) {
          closeSidebar();
        }
      });
    });
  }

  // ========================================
  // Form Validation Enhancement
  // ========================================
  function initFormValidation() {
    // Auto-uppercase SKU inputs
    document.querySelectorAll('input[name="Sku"]').forEach(input => {
      input.addEventListener('input', function() {
        this.value = this.value.toUpperCase();
      });
    });

    // Quantity validation (positive integer)
    document.querySelectorAll('input[name="Quantity"]').forEach(input => {
      input.addEventListener('input', function() {
        const value = parseInt(this.value, 10);
        if (isNaN(value) || value < 1) {
          this.setCustomValidity('Quantity must be a positive integer');
        } else {
          this.setCustomValidity('');
        }
      });
    });

    // Bootstrap 5 form validation styling
    const forms = document.querySelectorAll('.needs-validation');
    Array.from(forms).forEach(form => {
      form.addEventListener('submit', function(event) {
        if (!form.checkValidity()) {
          event.preventDefault();
          event.stopPropagation();
        }
        form.classList.add('was-validated');
      }, false);
    });
  }

  // ========================================
  // Tooltips & Popovers
  // ========================================
  function initTooltips() {
    const tooltipTriggerList = [].slice.call(document.querySelectorAll('[data-bs-toggle="tooltip"]'));
    tooltipTriggerList.map(function(tooltipTriggerEl) {
      return new bootstrap.Tooltip(tooltipTriggerEl);
    });
  }

  function initPopovers() {
    const popoverTriggerList = [].slice.call(document.querySelectorAll('[data-bs-toggle="popover"]'));
    popoverTriggerList.map(function(popoverTriggerEl) {
      return new bootstrap.Popover(popoverTriggerEl);
    });
  }

  // ========================================
  // Auto-dismiss Alerts
  // ========================================
  function initAutoDismissAlerts() {
    const alerts = document.querySelectorAll('.alert-dismissible:not(.persist)');
    alerts.forEach(alert => {
      // Auto-dismiss after 5 seconds
      setTimeout(() => {
        const bsAlert = bootstrap.Alert.getOrCreateInstance(alert);
        if (bsAlert) {
          bsAlert.close();
        }
      }, 5000);
    });
  }

  // ========================================
  // Table Enhancements
  // ========================================
  function initTableEnhancements() {
    // Add hover effect to table rows with actions
    document.querySelectorAll('.table-hover tbody tr').forEach(row => {
      row.style.cursor = 'pointer';
    });
  }

  // ========================================
  // Loading States for Forms
  // ========================================
  function initFormLoadingStates() {
    document.querySelectorAll('form').forEach(form => {
      form.addEventListener('submit', function() {
        // Confirmation-modal forms are intercepted before really submitting;
        // only show the loading state once the user has confirmed.
        if (form.hasAttribute('data-confirm-message') && form.dataset.confirmed !== 'true') {
          return;
        }
        const submitBtn = form.querySelector('button[type="submit"], input[type="submit"]');
        if (submitBtn && !submitBtn.disabled) {
          submitBtn.disabled = true;
          submitBtn.classList.add('loading');

          // Store original text
          const originalText = submitBtn.innerHTML;
          submitBtn.dataset.originalText = originalText;

          // Show spinner
          submitBtn.innerHTML = '<span class="spinner-border spinner-border-sm me-2" role="status" aria-hidden="true"></span>Saving...';

          // Re-enable after 10 seconds as fallback
          setTimeout(() => {
            submitBtn.disabled = false;
            submitBtn.classList.remove('loading');
            submitBtn.innerHTML = submitBtn.dataset.originalText || originalText;
          }, 10000);
        }
      });
    });
  }

  // ========================================
  // Confirmation Dialogs
  // ========================================
  function initConfirmations() {
    const modalEl = document.getElementById('confirmModal');
    if (!modalEl) {
      return;
    }

    const titleEl = document.getElementById('confirmModalTitle');
    const messageEl = document.getElementById('confirmModalMessage');
    const iconEl = document.getElementById('confirmModalIcon');
    const actionBtn = document.getElementById('confirmModalAction');
    let pendingForm = null;
    let modal = null;

    const variants = {
      danger: { buttonClass: 'btn-danger', iconClass: 'bi-exclamation-triangle text-danger' },
      success: { buttonClass: 'btn-success', iconClass: 'bi-check-circle text-success' },
      warning: { buttonClass: 'btn-warning', iconClass: 'bi-exclamation-triangle text-warning' },
      primary: { buttonClass: 'btn-primary', iconClass: 'bi-question-circle text-primary' }
    };

    actionBtn.addEventListener('click', function() {
      if (!pendingForm) {
        return;
      }
      const form = pendingForm;
      pendingForm = null;
      if (modal) {
        modal.hide();
      }
      form.dataset.confirmed = 'true';
      if (typeof form.requestSubmit === 'function') {
        form.requestSubmit();
      } else {
        form.submit();
      }
    });

    // If the user dismisses the modal without confirming, drop the pending
    // form so a stale confirmation can never submit later.
    modalEl.addEventListener('hidden.bs.modal', function() {
      pendingForm = null;
    });

    document.querySelectorAll('form[data-confirm-message]').forEach(form => {
      form.addEventListener('submit', function(e) {
        if (form.dataset.confirmed === 'true') {
          return; // already confirmed via the modal -- let it submit
        }
        e.preventDefault();
        pendingForm = form;

        titleEl.textContent = form.dataset.confirmTitle || 'Please confirm';
        messageEl.textContent = form.dataset.confirmMessage;
        actionBtn.textContent = form.dataset.confirmButton || 'Confirm';

        const variant = variants[form.dataset.confirmVariant] || variants.primary;
        actionBtn.className = 'btn ' + variant.buttonClass;
        if (iconEl) {
          iconEl.className = 'bi fs-5 ' + variant.iconClass;
        }

        if (typeof bootstrap !== 'undefined' && bootstrap.Modal) {
          if (!modal) {
            modal = new bootstrap.Modal(modalEl);
          }
          modal.show();
        } else {
          // Bootstrap failed to load -- submit without confirmation rather
          // than falling back to a native browser dialog.
          pendingForm = null;
          form.dataset.confirmed = 'true';
          if (typeof form.requestSubmit === 'function') {
            form.requestSubmit();
          } else {
            form.submit();
          }
        }
      });
    });
  }

  // ========================================
  // Keyboard Navigation Enhancements
  // ========================================
  function initKeyboardNavigation() {
    // Make card actions accessible via keyboard
    document.querySelectorAll('.card[onclick]').forEach(card => {
      card.setAttribute('tabindex', '0');
      card.setAttribute('role', 'button');

      card.addEventListener('keydown', function(e) {
        if (e.key === 'Enter' || e.key === ' ') {
          e.preventDefault();
          this.click();
        }
      });
    });
  }

  // ========================================
  // Theme Toggle (Placeholder)
  // ========================================
  function initThemeToggle() {
    const themeToggle = document.getElementById('themeToggle');
    if (themeToggle) {
      themeToggle.addEventListener('click', function() {
        const html = document.documentElement;
        const isDark = html.getAttribute('data-bs-theme') === 'dark';
        html.setAttribute('data-bs-theme', isDark ? 'light' : 'dark');
        localStorage.setItem('theme', isDark ? 'light' : 'dark');
      });
    }
  }

  // ========================================
  // Initialize All
  // ========================================
  function init() {
    // Wait for DOM to be ready
    if (document.readyState === 'loading') {
      document.addEventListener('DOMContentLoaded', initAll);
    } else {
      initAll();
    }
  }

  function initAll() {
    initSidebar();
    initFormValidation();
    initTooltips();
    initPopovers();
    initAutoDismissAlerts();
    initTableEnhancements();
    initFormLoadingStates();
    initConfirmations();
    initKeyboardNavigation();
    initThemeToggle();

    // Footer year (layout footer)
    var yearEl = document.getElementById('currentYear');
    if (yearEl) yearEl.textContent = new Date().getFullYear();

    // Initialize tooltips on dynamically added content
    document.addEventListener('htmx:afterSwap', function() {
      initTooltips();
      initPopovers();
      initFormValidation();
    });

    console.log('Inventory Management - Site JS initialized');
  }

  init();
})();