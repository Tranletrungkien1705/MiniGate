import React from 'react'
import { createRoot } from 'react-dom/client'
import { BrowserRouter } from 'react-router-dom'
import { VinaI18nProvider } from './vinacore-ui/index.js'
import App from './App.jsx'
import './styles.css'
import './brand.css'

if (window.location.hash && window.location.hash.startsWith('#/')) {
  window.history.replaceState(null, '', window.location.hash.slice(1))
}

createRoot(document.getElementById('root')).render(
  <VinaI18nProvider>
    <BrowserRouter>
      <App />
    </BrowserRouter>
  </VinaI18nProvider>
)
